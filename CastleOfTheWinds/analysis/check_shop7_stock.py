"""Execute original shop-seven stock generation and all six native item builders."""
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

def reset(random, level):
    cpu.mem_write(0xd0000, base)
    native['heap'] = base_heap.copy()
    native['next_handle'] = base_next_handle
    cpu.mem_write(0xd0000 + 0x4eb2, struct.pack('<I', random))
    cpu.mem_write(0xd0000 + 0x96, struct.pack('<H', level))

def record(handle):
    pointer, size = native['heap'][handle]
    return bytes(cpu.mem_read(0xd0000 + pointer, size))

digest = hashlib.sha256()
samples = []
observed = set()
case_hashes = []
case_randoms = []
for test in range(128):
    level = (rand() >> 8) % 26
    random = rand()
    reset(random, level)
    call(18, 0x7ee, [7])
    container = record(cpu.reg_read(UC_X86_REG_AX))
    count = struct.unpack_from('<H', container, 36)[0]
    assert count == 15, (test, count)
    records = []
    for index in range(count):
        handle = struct.unpack_from('<H', container, 43 + index * 5)[0]
        item = record(handle)
        assert item[0] in (1, 2, 12, 14, 15, 16) and item[9] & 1, (test, index, item.hex())
        observed.add(item[0])
        records.append(item)
    final_random = struct.unpack('<I', cpu.mem_read(0xd0000 + 0x4eb2, 4))[0]
    encoded = bytearray(struct.pack('<IH', final_random, count))
    for item in records:
        encoded.extend(struct.pack('<H', len(item)))
        encoded.extend(item)
    digest.update(encoded)
    case_hashes.append(hashlib.sha256(encoded).hexdigest())
    case_randoms.append(final_random)
    if test in (0, 2):
        samples.append(dict(test=test, level=level, beforeRandom=random,
                            afterRandom=final_random, items=[item.hex() for item in records]))

assert observed == {1, 2, 12, 14, 15, 16}, observed
result = dict(sourceSha256=hashlib.sha256(source).hexdigest(), shop=7, cases=128,
              itemsPerStock=15, observedKinds=sorted(observed), resultsSha256=digest.hexdigest(),
              caseHashes=case_hashes, caseRandoms=case_randoms, samples=samples,
              limits=['Actual1088:07ee shop-seven stock generation and native 1070 builders for potion, scroll, amulet, boots, belt and bag items execute. Full item records, identification flags, ordering and shared RNG are retained.',
                      'Successful logical heap imports only. Merchant presentation, purchases, sales and live browser appearance are not claimed.'])
out = root / 'CastleOfTheWinds/evidence/ghidra/shop7-stock-oracle-episode-1.json'
out.write_text(json.dumps(result, indent=2) + '\n')
print(json.dumps({key: value for key, value in result.items() if key != 'sample'}, indent=2))
