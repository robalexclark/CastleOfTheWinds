"""Inventory the Episode I 1080:070a jump table from the original executable.

This records source structure only. Cases are not classified or declared recovered.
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


def inventory(source):
    if hashlib.sha256(source).hexdigest() != SOURCE_HASH:
        raise ValueError('Original Episode I executable identity changed')
    ne = struct.unpack_from('<I', source, 60)[0]
    if source[ne:ne + 2] != b'NE':
        raise ValueError('Expected a Windows NE executable')
    table = ne + struct.unpack_from('<H', source, ne + 34)[0]
    shift = struct.unpack_from('<H', source, ne + 50)[0]
    sector, size = struct.unpack_from('<HH', source, table + 16 * 8)
    offset = sector << shift
    segment = source[offset:offset + (size or 65536)]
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
