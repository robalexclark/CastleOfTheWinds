// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1050:1af4; signature and types are provisional.
// Calls: []
// Callers: [FUN_1008_336c, FUN_1050_0494]

void __cdecl16far FUN_1050_1af4(void)

{
  undefined1 *puVar1;
  undefined2 *puVar2;
  int iVar3;
  undefined1 *puVar4;
  undefined2 *puVar5;
  
  puVar4 = (undefined1 *)&DAT_10f8_0ce2;
  for (iVar3 = 0x3000; iVar3 != 0; iVar3 = iVar3 + -1) {
    puVar1 = puVar4;
    puVar4 = puVar4 + 1;
    *puVar1 = 0;
  }
  puVar5 = (undefined2 *)&DAT_10f8_4962;
  for (iVar3 = 0x1fe; iVar3 != 0; iVar3 = iVar3 + -1) {
    puVar2 = puVar5;
    puVar5 = (undefined2 *)((int)puVar5 + 1);
    *(undefined1 *)puVar2 = 0;
  }
  return;
}


