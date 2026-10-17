// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1088:1910; signature and types are provisional.
// Calls: []
// Callers: [FUN_1050_0664]

void __cdecl16far FUN_1088_1910(void)

{
  uint uVar1;
  byte *pbVar2;
  int iVar3;
  uint uVar4;
  
  if (DAT_10f8_0096 == 0) {
    uVar1 = 0;
    uVar4 = 4;
  }
  else {
    uVar1 = 4;
    uVar4 = 10;
  }
  pbVar2 = (byte *)(uVar1 * 0xe + 0x522);
  if (uVar1 < uVar4) {
    iVar3 = uVar4 - uVar1;
    do {
      if (*(int *)(pbVar2 + 0xc) != 0) {
        *(undefined2 *)
         (*(int *)((undefined2 *)&DAT_10f8_4960)
                  [*(byte *)(((uint)pbVar2[1] + (uint)*pbVar2 * 0x40) * 3 + 0xce4)] + 2) =
             *(undefined2 *)(pbVar2 + 0xc);
        (pbVar2 + 0xc)[0] = 0;
        (pbVar2 + 0xc)[1] = 0;
      }
      pbVar2 = pbVar2 + 0xe;
      iVar3 = iVar3 + -1;
    } while (iVar3 != 0);
  }
  return;
}


