// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1088:144e; signature and types are provisional.
// Calls: [FUN_1040_1266, FUN_1088_135c, FUN_1040_1626]
// Callers: [FUN_1078_1964, FUN_1078_499e, FUN_1090_355a, FUN_1078_1142]

void __stdcall16far FUN_1088_144e(uint param_1,uint param_2,int param_3)

{
  uint uVar1;
  uint uVar2;
  int iVar3;
  uint uVar4;
  
  uVar1 = (uint)*(byte *)(param_3 + 0x16);
  uVar4 = (uint)*(byte *)(param_3 + 0x17);
  uVar2 = FUN_1040_1626(0,uVar4,uVar1,param_3);
  if (((param_2 != uVar1) || (uVar4 != param_1)) || (((*(byte *)(param_3 + 0xb) & 1) != 0) != uVar2)
     ) {
    if ((*(byte *)(param_3 + 0xb) & 1) != 0) {
      iVar3 = FUN_1040_1266(param_1,param_2);
      if (iVar3 != 0) {
        FUN_1088_135c((*(byte *)((param_2 * 0x40 + param_1) * 3 + 0xcf3) & 2) == 0,param_1,param_2);
      }
    }
    if (uVar2 != 0) {
      iVar3 = FUN_1040_1266(uVar4,uVar1);
      if (iVar3 != 0) {
        FUN_1088_135c(0,uVar4,uVar1);
      }
    }
  }
  return;
}


