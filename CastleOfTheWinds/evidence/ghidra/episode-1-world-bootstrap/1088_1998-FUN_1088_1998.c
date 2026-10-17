// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1088:1998; signature and types are provisional.
// Calls: []
// Callers: [FUN_1050_0714]

void __cdecl16far FUN_1088_1998(void)

{
  byte bVar1;
  uint uVar2;
  byte *pbVar3;
  uint uVar4;
  int local_8;
  
  if (DAT_10f8_0096 == 0) {
    uVar2 = 0;
    uVar4 = 4;
  }
  else {
    uVar2 = 4;
    uVar4 = 10;
  }
  pbVar3 = (byte *)(uVar2 * 0xe + 0x522);
  if (uVar2 < uVar4) {
    local_8 = uVar4 - uVar2;
    do {
      bVar1 = *(byte *)(((uint)pbVar3[1] + (uint)*pbVar3 * 0x40) * 3 + 0xce4);
      *(undefined2 *)(pbVar3 + 0xc) =
           *(undefined2 *)(*(int *)((undefined2 *)&DAT_10f8_4960)[bVar1] + 2);
      *(undefined2 *)(*(int *)((undefined2 *)&DAT_10f8_4960)[bVar1] + 2) = 0;
      pbVar3 = pbVar3 + 0xe;
      local_8 = local_8 + -1;
    } while (local_8 != 0);
  }
  return;
}


