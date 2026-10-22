// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1028:1430; signature and types are provisional.
// Calls: [FUN_1040_031a, FUN_1078_5112, FUN_1028_14c2]
// Callers: [FUN_1028_127e]

void __stdcall16far FUN_1028_1430(undefined2 *param_1)

{
  undefined2 uVar1;
  int iVar2;
  uint uVar3;
  undefined2 *puVar4;
  int iVar5;
  
  uVar1 = DAT_10d8_0090;
  iVar5 = DAT_10d8_0092 + DAT_10d8_0094;
  uVar3 = 0;
  if (DAT_10d8_0092 != 0) {
    do {
      iVar2 = FUN_1040_031a(uVar1);
      iVar5 = iVar5 + iVar2;
      uVar3 = uVar3 + 1;
    } while (uVar3 < DAT_10d8_0092);
  }
  iVar5 = iVar5 + DAT_10d8_4e18;
  if (DAT_10d8_4e2c != 0) {
    uVar1 = *(undefined2 *)*(undefined2 *)*param_1;
    puVar4 = (undefined2 *)&DAT_10d8_4e76;
    do {
      iVar2 = FUN_1078_5112(*puVar4,uVar1);
      if (iVar2 != 0) {
        iVar5 = iVar5 + (uint)*(byte *)((int)puVar4 + 3);
      }
      puVar4 = puVar4 + 3;
    } while (puVar4 < (undefined2 *)&DAT_10d8_4e8e);
  }
  if (iVar5 < 1) {
    iVar5 = 1;
  }
  FUN_1028_14c2(1,1,0,iVar5,param_1);
  return;
}


