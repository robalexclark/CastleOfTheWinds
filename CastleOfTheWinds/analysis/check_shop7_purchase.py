"""Replay one shop-seven potion purchase through the original item, currency and scheduler bodies."""
import contextlib, hashlib, io, json, runpy, struct
from pathlib import Path

with contextlib.redirect_stdout(io.StringIO()):
    env = runpy.run_path(str(Path(__file__).with_name("check_opening_world.py")))
globals().update({key: value for key, value in env.items() if not key.startswith("__")})
native = hook.__globals__
seed, level = 0xcd305e6a, 5
cpu.mem_write(0xd0000 + 0x4eb2, struct.pack("<I", seed))
cpu.mem_write(0xd0000 + 0x96, struct.pack("<H", level))
call(12, 0x18f6, [0, 1500, 0])
call(18, 0x7ee, [7])
stock = cpu.reg_read(UC_X86_REG_AX)
descriptor = 0x522 + 7 * 14
cpu.mem_write(0xd0000 + descriptor + 12, struct.pack("<H", stock))
cpu.mem_write(0xd0000 + 0x5ae, struct.pack("<H", 7))

def record(handle):
    pointer, size = native["heap"][handle]
    return bytes(cpu.mem_read(0xd0000 + pointer, size))

def slot(handle, index):
    return struct.unpack_from("<H", record(handle), 43 + index * 5)[0]

player = struct.unpack("<H", cpu.mem_read(0xd4dea, 2))[0]
bag = slot(player, 13)
item = slot(stock, 0)
item_record = record(item)
assert item_record[0:2] == bytes((1, 2)) and struct.unpack_from("<I", item_record, 2)[0] == 400
value = struct.unpack_from("<I", item_record, 2)[0]
call(18, 0x1a74, [value & 0xffff, value >> 16])
price = cpu.reg_read(UC_X86_REG_AX) | cpu.reg_read(UC_X86_REG_DX) << 16
assert price <= 1500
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

digest = hashlib.sha256()
for handle in sorted(native["heap"]):
    if handle < 0x6010 or handle >= 0x602a:
        raw = record(handle)
        digest.update(struct.pack("<HH", handle, len(raw)) + raw)
for offset, size in ((0x4d1c, 4), (0x3cfa, 4), (0x4c52, 7), (0x4d18, 2), (0x4c62, 4),
                     (0x4eb2, 4), (0x522, 112), (0x5ae, 4), (0x32c, 2)):
    digest.update(cpu.mem_read(0xd0000 + offset, size))
object_handle = struct.unpack("<H", cpu.mem_read(0xd4960 + 3 * 2, 2))[0]
digest.update(record(object_handle))
knowledge_offset = 0x3d6c + (item_record[1] >> 3)
result = dict(sourceSha256=hashlib.sha256(source).hexdigest(), shop=7, level=level, seed=seed,
              itemIndex=0, itemKind=item_record[0], itemSubtype=item_record[1], itemHex=item_record.hex(),
              price=price, clock=struct.unpack("<I", cpu.mem_read(0xd3cfa, 4))[0],
              rng=struct.unpack("<I", cpu.mem_read(0xd4eb2, 4))[0],
              knowledgeOffset=knowledge_offset, knowledgeByte=cpu.mem_read(0xd0000 + knowledge_offset, 1)[0],
              bagCount=struct.unpack_from("<H", record(bag), 36)[0],
              stockCount=struct.unpack_from("<H", record(stock), 36)[0],
              stateSha256=digest.hexdigest(),
              limitations=["Original shop-seven stock generation, selected item transfer, price, currency debit, mode-two identification and 100-unit scheduler charge execute.",
                           "Successful logical heap and scheduler UI/message boundaries only; merchant entry/presentation and browser rendering are not replayed."])
out = root / "CastleOfTheWinds/evidence/ghidra/shop7-purchase-oracle-episode-1.json"
out.write_text(json.dumps(result, indent=2) + "\n")
print(json.dumps(result, indent=2))
