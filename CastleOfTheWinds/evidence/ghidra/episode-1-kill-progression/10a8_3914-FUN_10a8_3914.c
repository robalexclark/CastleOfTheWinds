// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10a8:3914; signature and types are provisional.
// Calls: [FUN_10a8_1e5c]
// Callers: [FUN_1058_1398, FUN_1058_155c]

void __cdecl16far FUN_10a8_3914(void)

{
  char cVar1;
  uint uVar2;
  
  uVar2 = 0x63a;
  do {
    if (((*(char *)(uVar2 + 4) != -1) && (*(char *)(uVar2 + 4) != -2)) &&
       (cVar1 = (char)((*(char *)(uVar2 + 3) * 3) / 2) - (char)DAT_10f8_4d04 / '\x04',
       *(char *)(uVar2 + 4) = cVar1, cVar1 < '\x01')) {
      *(undefined1 *)(uVar2 + 4) = 1;
    }
    uVar2 = uVar2 + 0xc;
  } while (uVar2 < 0x7ea);
  FUN_10a8_1e5c();
  return;
}


