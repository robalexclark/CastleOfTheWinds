"""Read original Episode I dispatch and room-table structure.

The CLI records1080:070a targets. The ledger also uses factory_inventory for
1068:07c2 and room_inventory for the shipped room tables. These decoders do not classify gameplay as recovered.
"""
import argparse
import hashlib
import json
import os
import struct
import tempfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
SOURCE = ROOT.parent / 'castwind/castle1/CASTLE1.EXE'
OUTPUT = ROOT / 'analysis/recovery/episode-1-effect-dispatch.json'
SOURCE_HASH = 'e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0'
PREFIX = bytes.fromhex('8bc1483da5007603e9b309d1e0932effa7360790')


def native_segment(source, index):
    if hashlib.sha256(source).hexdigest() != SOURCE_HASH:
        raise ValueError('Original Episode I executable identity changed')
    ne = struct.unpack_from('<I', source, 60)[0]
    if source[ne:ne + 2] != b'NE':
        raise ValueError('Expected a Windows NE executable')
    table = ne + struct.unpack_from('<H', source, ne + 34)[0]
    shift = struct.unpack_from('<H', source, ne + 50)[0]
    sector, size, flags = struct.unpack_from('<HHH', source, table + index * 8)
    offset = sector << shift
    segment = source[offset:offset + (size or 65536)]
    relocations = []
    if flags & 0x100:
        cursor = offset + (size or 65536)
        count = struct.unpack_from('<H', source, cursor)[0]
        relocations = [struct.unpack_from('<BBHHH', source, cursor + 2 + i * 8) for i in range(count)]
    return segment, relocations


def inventory(source):
    segment, _ = native_segment(source, 16)
    if segment[0x722:0x736] != PREFIX:
        raise ValueError('Native effect dispatcher instructions changed')
    table_bytes = segment[0x736:0x736 + 166 * 2]
    targets = struct.unpack('<166H', table_bytes)
    if any(target >= len(segment) for target in targets):
        raise ValueError('Native dispatch target exceeds its segment')
    return dict(sourceSha256=SOURCE_HASH, nativeSegment='1080', entry='070a',
                tableOffset='0736', tableSha256=hashlib.sha256(table_bytes).hexdigest(),
                slotCount=166, outOfRangeTarget='10e0',
                note='Raw native targets only; cases are not accounted for until linked to a reviewed ledger status.',
                cases=[dict(effect=index + 1, target=f'{target:04x}') for index, target in enumerate(targets)])


def fountain_inventory(source):
    segment, _ = native_segment(source, 17)
    # Original1050:206c caps category5/9 generation at23/27 before RNG(cap-1)+1.
    return [dict(category=category, subtype=index, nativeEntry=f'1088:{start+index*9:04x}',
                 effect=effect, parameter=parameter, arg0=arg0, arg1=arg1, timed=bool(timed))
            for category, start, count in ((5,0x2428,23),(9,0x2335,27))
            for index in range(count)
            for effect,parameter,arg0,arg1,timed in [struct.unpack_from('<4HB',segment,start+index*9)]]


def factory_inventory(source):
    """Read1068:07c2's twenty original jump slots and their actual far callees."""
    segment, relocations = native_segment(source, 13)
    prefix = bytes.fromhex('8bd68bc6483d13007603e9e801d1e0932effa7700890')
    if segment[0x85a:0x870] != prefix:
        raise ValueError('Native item factory dispatch instructions changed')
    selectors = set()
    for source_type, flags, address, target_segment, target_offset in relocations:
        if (source_type, flags, target_segment, target_offset) != (2, 0, 15, 0):
            continue
        while address != 0xffff:
            if address in selectors or address + 2 > len(segment):
                raise ValueError('Invalid item factory relocation chain')
            selectors.add(address)
            address = struct.unpack_from('<H', segment, address)[0]
    arm_prefix = bytes.fromhex('8b760c8b7e08ff76fc5756ff76069a')
    result = []
    for kind, target in enumerate(struct.unpack_from('<20H', segment, 0x870), 1):
        if segment[target:target + len(arm_prefix)] != arm_prefix or target + 17 not in selectors:
            raise ValueError('Item factory slot has an unknown callee envelope')
        callee = struct.unpack_from('<H', segment, target + 15)[0]
        result.append(dict(kind=kind, target=f'{target:04x}', nativeEntry=f'1070:{callee:04x}'))
    return result


def room_inventory(source):
    """Read the shipped room definitions/shapes and every level's fixed callers."""
    rooms, _ = native_segment(source, 23)
    generation, _ = native_segment(source, 10)
    shapes=[]
    for index in range(14):
        header=struct.unpack_from('<H',rooms,0x43+index*2)[0]
        grid=struct.unpack_from('<H',rooms,0x634+index*2)[0]
        height,width=rooms[header:header+2]
        if header+12>len(rooms) or not height or not width or grid+height*width>len(rooms):
            raise ValueError('Native room shape exceeds its original segment')
        shapes.append(dict(shape=index,header=f'{header:04x}',grid=f'{grid:04x}',width=width,height=height))
    definitions=[]
    for index in range(23):
        offset=0x6e+index*25
        shape=rooms[offset]
        if shape>=len(shapes):raise ValueError('Native room definition has no shape')
        definitions.append(dict(definition=index,nativeEntry=f'10b8:{offset:04x}',shape=shape))
    fixed=[]
    for level in range(3,21):
        pointer=struct.unpack_from('<H',generation,0x67+level*36)[0]
        count=struct.unpack_from('<H',generation,pointer)[0] if pointer else 0
        if pointer and pointer+2+count*27>len(generation):raise ValueError('Native fixed room table exceeds its segment')
        selected=[struct.unpack_from('<H',generation,pointer+2+i*27)[0] for i in range(count)]
        if any(index>=len(definitions) for index in selected):raise ValueError('Native fixed caller has no room definition')
        fixed.append(dict(level=level,pointer=f'{pointer:04x}',definitions=selected))
    return dict(definitions=definitions,shapes=shapes,fixedTables=fixed)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--write', action='store_true', help='Write the generated structural inventory atomically')
    args = parser.parse_args()
    result = inventory(SOURCE.read_bytes())
    expected = json.dumps(result, indent=2) + '\n'
    if args.write:
        with tempfile.NamedTemporaryFile(mode='w', dir=OUTPUT.parent, delete=False) as file:
            name = file.name
            file.write(expected)
        try:
            os.replace(name, OUTPUT)
        finally:
            if os.path.exists(name):
                os.unlink(name)
    elif OUTPUT.read_text() != expected:
        raise ValueError('Native effect dispatch inventory is stale')
    print(f"PASS native effect dispatch inventory: {result['slotCount']} raw slots; classifications remain pending")


if __name__ == '__main__':
    main()
