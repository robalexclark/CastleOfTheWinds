// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1040:140c; signature and types are provisional.
// Calls: [FUN_1040_149e, FUN_1058_0314, FUN_1090_2c48]
// Callers: [FUN_1040_125a]

void __stdcall16far FUN_1040_140c(undefined2 *param_1)

{
  undefined2 uVar1;
  int iVar2;
  uint uVar3;
  undefined2 *puVar4;
  int iVar5;
  
  uVar1 = DAT_10f8_0090;
  iVar5 = DAT_10f8_0092 + DAT_10f8_0094;
  uVar3 = 0;
  if (DAT_10f8_0092 != 0) {
    do {
      iVar2 = FUN_1058_0314(uVar1);
      iVar5 = iVar5 + iVar2;
      uVar3 = uVar3 + 1;
    } while (uVar3 < DAT_10f8_0092);
  }
  iVar5 = iVar5 + DAT_10f8_4d12;
  if (DAT_10f8_4d26 != 0) {
    uVar1 = *(undefined2 *)*(undefined2 *)*param_1;
    puVar4 = (undefined2 *)&DAT_10f8_4d70;
    do {
      iVar2 = FUN_1090_2c48(*puVar4,uVar1);
      if (iVar2 != 0) {
        iVar5 = iVar5 + (uint)*(byte *)((int)puVar4 + 3);
      }
      puVar4 = puVar4 + 3;
    } while (puVar4 < (undefined2 *)&DAT_10f8_4d88);
  }
  if (iVar5 < 1) {
    iVar5 = 1;
  }
  FUN_1040_149e(1,1,0,iVar5,param_1);
  return;
}


