"""Execute original shop-4 stock generation with its real equipment factories."""
import contextlib, io, runpy, struct, hashlib, json
from pathlib import Path

with contextlib.redirect_stdout(io.StringIO()):
    env = runpy.run_path(str(Path(__file__).with_name('check_opening_world.py')))
globals().update({key: value for key, value in env.items() if not key.startswith('__')})
native = hook.__globals__
base = bytes(cpu.mem_read(0xd0000, 65536))
base_heap = native['heap'].copy()
base_next_handle = native['next_handle']
seed = 0x12345678

def rand():
    global seed
    seed = (1664525 * seed + 1013904223) & 0xffffffff
    return seed

def reset(random):
    cpu.mem_write(0xd0000, base)
    native['heap'] = base_heap.copy()
    native['next_handle'] = base_next_handle
    cpu.mem_write(0xd4eb2, struct.pack('<I', random))

def record(handle):
    pointer, size = native['heap'][handle]
    return bytes(cpu.mem_read(0xd0000 + pointer, size))

digest = hashlib.sha256()
sample = []
kinds = set()
for test in range(128):
    level = (rand() >> 8) % 26
    random = rand()
    reset(random)
    cpu.mem_write(0xd0000 + 0x96, struct.pack('<H', level))
    call(18, 0x7ee, [4])
    container = record(cpu.reg_read(UC_X86_REG_AX))
    count = struct.unpack_from('<H', container, 36)[0]
    assert count == 14, (test, count)
    records = []
    for index in range(count):
        handle = struct.unpack_from('<H', container, 43 + index * 5)[0]
        item = record(handle)
        assert item[0] in (7, 8, 9, 10, 11) and item[9] & 1, (test, index, item.hex())
        kinds.add(item[0])
        records.append(item)
    final_random = struct.unpack('<I', cpu.mem_read(0xd0000 + 0x4eb2, 4))[0]
    digest.update(struct.pack('<IH', final_random, count))
    for item in records:
        digest.update(struct.pack('<H', len(item)))
        digest.update(item)
    if test == 0:
        sample = [item.hex() for item in records]

assert kinds == {7, 8, 9, 10, 11}, kinds
result = dict(sourceSha256=hashlib.sha256(source).hexdigest(), shop=4, cases=128,
              itemsPerStock=14, observedKinds=sorted(kinds), resultsSha256=digest.hexdigest(),
              sample=sample,
              limits=['Actual1088:07ee shop-4 stock generation and native1070 equipment builders7..11 execute; stored records, identification bits, ordering and shared RNG are retained.',
                      'Successful logical heap imports only. Merchant entry presentation, transactions and restocking are not claimed.'])
out = root / 'CastleOfTheWinds/evidence/ghidra/shop4-stock-oracle-episode-1.json'
out.write_text(json.dumps(result, indent=2) + '\n')
print(json.dumps({key: value for key, value in result.items() if key != 'sample'}, indent=2))
