// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1010:1b0a; signature and types are provisional.
// Calls: []
// Callers: [FUN_1010_042e, FUN_1010_01b0]

undefined2 * __cdecl16far FUN_1010_1b0a(void)

{
  undefined2 *puVar1;
  
  puVar1 = (undefined2 *)0xa30;
  while( true ) {
    if (DAT_10f8_0900 < puVar1) {
      return (undefined2 *)0x0;
    }
    if ((*(byte *)(puVar1 + 3) & 0x83) == 0) break;
    puVar1 = puVar1 + 4;
  }
  *(undefined1 *)(puVar1 + 3) = 0;
  puVar1[1] = 0;
  puVar1[2] = 0;
  *puVar1 = 0;
  *(undefined1 *)((int)puVar1 + 7) = 0xff;
  return puVar1;
}


