"""Replay shop-seven (or an explicitly selected shop's) purchases for every affordable
stock kind through the original item, currency and scheduler bodies."""
import contextlib, hashlib, io, json, runpy, struct, sys
from pathlib import Path

with contextlib.redirect_stdout(io.StringIO()):
    env = runpy.run_path(str(Path(__file__).with_name("check_opening_world.py")))
globals().update({key: value for key, value in env.items() if not key.startswith("__")})
native = hook.__globals__
shop = int(sys.argv[1]) if len(sys.argv) > 1 else 7
if shop not in (1, 7):
    raise SystemExit("shop must be 1 or 7")
shop_name = {1: "one", 7: "seven"}[shop]
seed, level = 0xcd305e6a, 5
base = bytes(cpu.mem_read(0xd0000, 65536))
base_heap = native["heap"].copy()
base_next_handle = native["next_handle"]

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

knowledge_offsets = {1: 0x3d6c, 2: 0x3d7c, 3: 0x4100, 4: 0x3d81}
cases = []
skipped = []
for item_index in range(15):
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
    # The final stock entry is a coin purse whose insertion walks the unmodeled USER GETDC
    # graphics path in this headless oracle; kind16 is already covered by items 12 and 13.
    if item_index == 14:
        skipped.append(dict(itemIndex=item_index, itemKind=item_record[0], itemSubtype=item_record[1],
                            itemHex=item_record.hex(), value=value, price=price,
                            reason="affordable, but the transfer reaches an unmodeled USER GETDC graphics path"))
        continue
    call(14, 0x6d4, [0xffff, stock, item])
    call(14, 0x162, [1, 0xffff, bag, item])
    assert cpu.reg_read(UC_X86_REG_AX) != 0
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
              cases=cases, skipped=skipped, unidentifiedCases=unidentified_cases, unidentifiedSkipped=unidentified_skipped,
              limitations=[f"Original shop-{shop_name} stock generation, selected item transfer, price, currency debit, mode-two identification and 100-unit scheduler charge execute for every stock entry affordable under the original 1,500-coin grant except the final coin purse, followed by the native acceptance weight, sale price, bag-to-stock transfer, credit plan and second 100-unit scheduler charge.",
                           "Unidentified sale cases create mode64 records, insert them without the mode-two identification call, then execute the same acceptance weight, unknown-item sale quote, bag-to-stock transfer, credit plan and 100-unit scheduler charge. The quote covers kinds1/2/3/4/12/14 fallback values, charged records at merchant6 and the merchant-three cap; records and knowledge bytes remain unchanged.",
                           "Four stock entries priced above 1,500 exercise only the native unaffordable refusal; they are recorded under skipped and are not purchase cases. The final kind16/subtype5 purse is affordable but its transfer reaches an unmodeled USER GETDC graphics path; kind16 is covered by items 12 and 13.",
                           "Successful logical heap and scheduler UI/message boundaries only; merchant entry/presentation and browser rendering are not replayed."])
out = Path(__file__).resolve().parents[1] / f"evidence/ghidra/shop{shop}-purchase-oracle-episode-1.json"
out.write_text(json.dumps(result, indent=2) + "\n")
print(f"wrote shop {shop}: {len(cases)} purchase cases, skipped {len(skipped)} entries and {len(unidentified_cases)} unidentified sale cases")
