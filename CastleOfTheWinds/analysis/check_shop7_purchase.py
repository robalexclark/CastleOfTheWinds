"""Replay shop-seven (or an explicitly selected shop's) purchases for every affordable
stock kind through the original item, currency and scheduler bodies."""
import contextlib, hashlib, io, json, runpy, struct, sys
from pathlib import Path

with contextlib.redirect_stdout(io.StringIO()):
    env = runpy.run_path(str(Path(__file__).with_name("check_opening_world.py")))
globals().update({key: value for key, value in env.items() if not key.startswith("__")})
native = hook.__globals__
shop = int(sys.argv[1]) if len(sys.argv) > 1 else 7
if shop not in (1, 5, 6, 7):
    raise SystemExit("shop must be 1, 5, 6 or 7")
shop_name = {1: "one", 5: "five", 6: "six", 7: "seven"}[shop]
stock_count = {1: 15, 5: 12, 6: 18, 7: 15}[shop]
seed, level = 0xcd305e6a, 5
base = bytes(cpu.mem_read(0xd0000, 65536))
base_heap = native["heap"].copy()
base_next_handle = native["next_handle"]
presentation_stubs = {address: pair for address, pair in native["stubs"].items()
                      if pair in {(3, ordinal) for ordinal in (33, 61, 62, 66, 68, 85, 124)}}
for address in presentation_stubs:
    native["stubs"].pop(address)

def purchase_presentation_hook(cpu, address, size, user):
    if address not in presentation_stubs:
        return
    sp = cpu.reg_read(UC_X86_REG_SP)
    _, ordinal = presentation_stubs[address]
    if ordinal == 66:
        ret(2, 0x7777)
    elif ordinal == 33:
        offset, selector = struct.unpack("<2H", cpu.mem_read(0xd0000 + sp + 4, 4))
        cpu.mem_write((selector << 4) + offset, struct.pack("<4H", 0, 0, 640, 480))
        ret(6, 1)
    else:
        purge = {61: 14, 62: 8, 68: 4, 85: 14, 124: 2}[ordinal]
        ret(purge, 1)

cpu.hook_add(UC_HOOK_CODE, purchase_presentation_hook)

def record(handle):
    pointer, size = native["heap"][handle]
    return bytes(cpu.mem_read(0xd0000 + pointer, size))

def slot(handle, index):
    return struct.unpack_from("<H", record(handle), 43 + index * 5)[0]

def digest():
    value = hashlib.sha256()
    for handle in sorted(native["heap"]):
        if handle < 0x6010 or handle >= 0x602a:
            raw = record(handle)
            value.update(struct.pack("<HH", handle, len(raw)) + raw)
    for offset, size in ((0x4d1c, 4), (0x3cfa, 4), (0x4c52, 7), (0x4d18, 2), (0x4c62, 4),
                         (0x4eb2, 4), (0x522, 112), (0x5ae, 4), (0x32c, 2)):
        value.update(cpu.mem_read(0xd0000 + offset, size))
    object_handle = struct.unpack("<H", cpu.mem_read(0xd4960 + 3 * 2, 2))[0]
    value.update(record(object_handle))
    return value.hexdigest()

def wallet_total(player_handle):
    wallet_root = slot(player_handle, 14)
    coin_values = [struct.unpack_from("<I", record(slot(wallet_root, i)), 18)[0] if slot(wallet_root, i) else 0
                   for i in range(4)]
    return coin_values[0] + coin_values[1] * 10 + coin_values[2] * 100 + coin_values[3] * 1000

def reset():
    cpu.mem_write(0xd0000, base)
    native["heap"] = base_heap.copy()
    native["next_handle"] = base_next_handle
    cpu.mem_write(0xd0000 + 0x4eb2, struct.pack("<I", seed))
    cpu.mem_write(0xd0000 + 0x96, struct.pack("<H", level))
    # Native1008:04ca derives DS:4134 from GetTextMetrics height + external leading.
    cpu.mem_write(0xd0000 + 0x4134, struct.pack("<H", 24))

knowledge_offsets = {1: 0x3d6c, 2: 0x3d7c, 3: 0x4100, 4: 0x3d81}
cases = []
skipped = []
transfer_refusals = []
for item_index in range(stock_count):
    reset()
    call(12, 0x18f6, [0, 1500, 0])
    call(18, 0x7ee, [shop])
    stock = cpu.reg_read(UC_X86_REG_AX)
    descriptor = 0x522 + shop * 14
    cpu.mem_write(0xd0000 + descriptor + 12, struct.pack("<H", stock))
    cpu.mem_write(0xd0000 + 0x5ae, struct.pack("<H", shop))
    player = struct.unpack("<H", cpu.mem_read(0xd4dea, 2))[0]
    bag = slot(player, 13)
    item = slot(stock, item_index)
    item_record = record(item)
    value = struct.unpack_from("<I", item_record, 2)[0]
    call(18, 0x1a74, [value & 0xffff, value >> 16])
    price = cpu.reg_read(UC_X86_REG_AX) | cpu.reg_read(UC_X86_REG_DX) << 16
    if price > 1500:
        skipped.append(dict(itemIndex=item_index, itemKind=item_record[0], itemSubtype=item_record[1],
                            itemHex=item_record.hex(), value=value, price=price))
        continue
    before_transfer = digest()
    bag_before = record(bag)
    call(14, 0x6d4, [0xffff, stock, item])
    call(14, 0x162, [1, 0xffff, bag, item])
    if cpu.reg_read(UC_X86_REG_AX) == 0:
        call(14, 0x162, [1, 0xffff, stock, item])
        stock_count = struct.unpack_from("<H", record(stock), 36)[0]
        assert (cpu.reg_read(UC_X86_REG_AX) != 0 and record(bag) == bag_before and
                item in [slot(stock, i) for i in range(stock_count)]), item_index
        after_transfer = digest()
        transfer_refusals.append(dict(itemIndex=item_index, itemKind=item_record[0], itemSubtype=item_record[1],
                                      itemHex=item_record.hex(), nativeReturn=0,
                                      bagHex=record(bag).hex(), stockHex=record(stock).hex(),
                                      beforeStateSha256=before_transfer, afterStateSha256=after_transfer,
                                      clock=struct.unpack("<I", cpu.mem_read(0xd3cfa, 4))[0],
                                      rng=struct.unpack("<I", cpu.mem_read(0xd4eb2, 4))[0]))
        skipped.append(dict(itemIndex=item_index, itemKind=item_record[0], itemSubtype=item_record[1],
                            itemHex=item_record.hex(), value=value, price=price,
                            reason="native1068:0162 refuses insertion into the captured player's bag"))
        continue
    if price:
        call(12, 0x176a, [price & 0xffff, price >> 16])
    pointer, _ = native["heap"][item]
    call(14, 0x1956, [2, pointer])
    call(12, 0x10b8, [100, 0])
    elapsed = cpu.reg_read(UC_X86_REG_AX)
    call(12, 0xbb0, [0, elapsed])

    purchase_sha = digest()
    purchase_clock = struct.unpack("<I", cpu.mem_read(0xd3cfa, 4))[0]
    purchase_rng = struct.unpack("<I", cpu.mem_read(0xd4eb2, 4))[0]
    purchase_wallet = wallet_total(player)
    purchase_bag = struct.unpack_from("<H", record(bag), 36)[0]
    purchase_stock = struct.unpack_from("<H", record(stock), 36)[0]
    knowledge_offset = knowledge_offsets.get(item_record[0], -1)

    call(18, 0xb2e, [item_record[1], item_record[0]])
    acceptance = cpu.reg_read(UC_X86_REG_AX) & 255
    assert acceptance != 0
    pointer, _ = native["heap"][item]
    call(15, 0x2a9c, [pointer])
    sale_price = cpu.reg_read(UC_X86_REG_AX) | cpu.reg_read(UC_X86_REG_DX) << 16
    call(14, 0x6d4, [0xffff, bag, item])
    call(14, 0x162, [1, 0xffff, stock, item])
    assert cpu.reg_read(UC_X86_REG_AX) != 0
    if sale_price:
        call(12, 0x19e0, [sale_price & 0xffff, sale_price >> 16])
    call(12, 0x10b8, [100, 0])
    elapsed = cpu.reg_read(UC_X86_REG_AX)
    call(12, 0xbb0, [0, elapsed])
    sale = dict(price=sale_price, acceptance=acceptance, wallet=wallet_total(player),
                clock=struct.unpack("<I", cpu.mem_read(0xd3cfa, 4))[0],
                rng=struct.unpack("<I", cpu.mem_read(0xd4eb2, 4))[0],
                bagCount=struct.unpack_from("<H", record(bag), 36)[0],
                stockCount=struct.unpack_from("<H", record(stock), 36)[0],
                stateSha256=digest())

    cases.append(dict(
        itemIndex=item_index, itemKind=item_record[0], itemSubtype=item_record[1],
        itemHex=item_record.hex(), value=value, price=price,
        clock=purchase_clock, wallet=purchase_wallet, rng=purchase_rng,
        knowledgeOffset=knowledge_offset,
        knowledgeByte=(cpu.mem_read(0xd0000 + knowledge_offset, 1)[0] if knowledge_offset >= 0 else -1),
        bagCount=purchase_bag, stockCount=purchase_stock,
        stateSha256=purchase_sha, sale=sale))

unidentified_cases = []
unidentified_skipped = []
for merchant, kind, subtype in ([(7, 1, 2), (7, 1, 15), (7, 2, 5), (7, 2, 18),
                                 (7, 12, 1), (7, 14, 1), (6, 1, 5), (6, 2, 9), (6, 3, 3), (6, 4, 1),
                                 (3, 1, 5), (3, 4, 1)] if shop == 7 else []):
    reset()
    call(12, 0x18f6, [0, 1500, 0])
    call(18, 0x7ee, [7])
    stock = cpu.reg_read(UC_X86_REG_AX)
    descriptor = 0x522 + merchant * 14
    cpu.mem_write(0xd0000 + descriptor + 12, struct.pack("<H", stock))
    cpu.mem_write(0xd0000 + 0x5ae, struct.pack("<H", merchant))
    player = struct.unpack("<H", cpu.mem_read(0xd4dea, 2))[0]
    bag = slot(player, 13)
    factory_random_before = struct.unpack("<I", cpu.mem_read(0xd4eb2, 4))[0]
    call(14, 0x07c2, [64, subtype, kind, level]); item = cpu.reg_read(UC_X86_REG_AX)
    factory_random_after = struct.unpack("<I", cpu.mem_read(0xd4eb2, 4))[0]
    item_record = record(item)
    if item_record[0] != kind or item_record[1] != subtype or (item_record[9] & 1) != 0:
        unidentified_skipped.append(dict(itemKind=kind, itemSubtype=subtype, itemHex=item_record.hex(),
                                          reason="mode64 did not produce the expected unidentified record"))
        continue
    call(14, 0x162, [1, 0xffff, bag, item])
    assert cpu.reg_read(UC_X86_REG_AX) != 0
    item_record = record(item)
    value = struct.unpack_from("<I", item_record, 2)[0]
    knowledge_offset = knowledge_offsets.get(item_record[0], -1)
    known = knowledge_offset >= 0 and \
        (cpu.mem_read(0xd0000 + knowledge_offset + (item_record[1] >> 3), 1)[0] & (1 << (item_record[1] & 7))) != 0
    if known:
        unidentified_skipped.append(dict(itemKind=kind, itemSubtype=subtype, itemHex=item_record.hex(),
                                          reason="subtype is already known in the player's knowledge map"))
        continue
    call(18, 0xb2e, [item_record[1], item_record[0]])
    acceptance = cpu.reg_read(UC_X86_REG_AX) & 255
    if acceptance == 0:
        unidentified_skipped.append(dict(itemKind=kind, itemSubtype=subtype, itemHex=item_record.hex(),
                                          reason="merchant does not buy this kind"))
        continue
    knowledge_before = cpu.mem_read(0xd0000 + knowledge_offset, 1)[0] if knowledge_offset >= 0 else -1
    flags_before = item_record[9]
    state_before = digest()
    wallet_before = wallet_total(player)
    clock_before = struct.unpack("<I", cpu.mem_read(0xd3cfa, 4))[0]
    rng_before = struct.unpack("<I", cpu.mem_read(0xd4eb2, 4))[0]
    bag_before = struct.unpack_from("<H", record(bag), 36)[0]
    stock_before = struct.unpack_from("<H", record(stock), 36)[0]
    pointer, _ = native["heap"][item]
    call(15, 0x2a9c, [pointer])
    sale_price = cpu.reg_read(UC_X86_REG_AX) | cpu.reg_read(UC_X86_REG_DX) << 16
    call(14, 0x6d4, [0xffff, bag, item])
    call(14, 0x162, [1, 0xffff, stock, item])
    assert cpu.reg_read(UC_X86_REG_AX) != 0
    if sale_price:
        call(12, 0x19e0, [sale_price & 0xffff, sale_price >> 16])
    call(12, 0x10b8, [100, 0])
    elapsed = cpu.reg_read(UC_X86_REG_AX)
    call(12, 0xbb0, [0, elapsed])
    item_after = record(item)
    unidentified_cases.append(dict(
        merchant=merchant, itemKind=item_record[0], itemSubtype=item_record[1],
        itemHexBefore=item_record.hex(), itemHexAfter=item_after.hex(), value=value,
        factoryMode=64, factoryLevel=level, factoryRandomBefore=factory_random_before,
        factoryRandomAfter=factory_random_after, acceptance=acceptance, salePrice=sale_price,
        knowledgeOffset=knowledge_offset, knowledgeBefore=knowledge_before,
        knowledgeAfter=(cpu.mem_read(0xd0000 + knowledge_offset, 1)[0] if knowledge_offset >= 0 else -1),
        flagsBefore=flags_before, flagsAfter=item_after[9],
        walletBefore=wallet_before, walletAfter=wallet_total(player),
        clockBefore=clock_before, clockAfter=struct.unpack("<I", cpu.mem_read(0xd3cfa, 4))[0],
        rngBefore=rng_before, rngAfter=struct.unpack("<I", cpu.mem_read(0xd4eb2, 4))[0],
        bagCountBefore=bag_before, bagCountAfter=struct.unpack_from("<H", record(bag), 36)[0],
        stockCountBefore=stock_before, stockCountAfter=struct.unpack_from("<H", record(stock), 36)[0],
        stateSha256Before=state_before, stateSha256After=digest()))

result = dict(sourceSha256=hashlib.sha256(source).hexdigest(), shop=shop, level=level, seed=seed,
              cases=cases, skipped=skipped, transferRefusals=transfer_refusals,
              unidentifiedCases=unidentified_cases, unidentifiedSkipped=unidentified_skipped,
              limitations=[f"Original shop-{shop_name} stock generation, selected item transfer, price, currency debit, mode-two identification and 100-unit scheduler charge execute for every stock entry affordable under the original 1,500-coin grant, followed by the native acceptance weight, sale price, bag-to-stock transfer, credit plan and second 100-unit scheduler charge.",
                           "Unidentified sale cases create mode64 records, insert them without the mode-two identification call, then execute the same acceptance weight, unknown-item sale quote, bag-to-stock transfer, credit plan and 100-unit scheduler charge. The quote covers kinds1/2/3/4/12/14 fallback values, charged records at merchant6 and the merchant-three cap; records and knowledge bytes remain unchanged.",
                           "Four stock entries priced above 1,500 exercise only the native unaffordable refusal; they are recorded under skipped and are not purchase cases. The final kind16/subtype5 purse is affordable but native1068:0162 refuses insertion in this captured starting inventory; its full merchant feedback/time wrapper is not exercised.",
                           "The purse transfer calls native1048:00ca text/scroll presentation. USER drawing calls are bounded shims; DS:4134 is set to24 from the existing text-metric shim values (height16 plus external leading8). Original window geometry and pixels remain unverified."])
out = Path(__file__).resolve().parents[1] / f"evidence/ghidra/shop{shop}-purchase-oracle-episode-1.json"
out.write_text(json.dumps(result, indent=2) + "\n")
print(f"wrote shop {shop}: {len(cases)} purchase cases, skipped {len(skipped)} entries and {len(unidentified_cases)} unidentified sale cases")
