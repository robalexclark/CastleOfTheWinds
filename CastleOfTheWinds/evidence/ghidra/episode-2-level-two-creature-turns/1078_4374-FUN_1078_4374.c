// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1078:4374; signature and types are provisional.
// Calls: [FUN_1010_0bb8, FUN_1010_0b0a, FUN_1040_031a]
// Callers: [FUN_1078_4022, FUN_1078_4204]

undefined2 __stdcall16far FUN_1078_4374(int param_1,int param_2)

{
  int iVar1;
  uint uVar2;
  undefined4 uVar3;
  long lVar4;
  undefined2 uVar5;
  undefined2 uVar6;
  uint local_8;
  
  if ((*(byte *)(param_1 + 2) & 0xf0) == 0) {
    uVar6 = 0;
    uVar5 = 1000;
    iVar1 = ((*(int *)((uint)*(byte *)(param_2 + 1) * 0x12 + 0xbd) * 10 - (int)DAT_10d8_4e2e) -
            DAT_10d8_4e14) + 0x109;
    uVar3 = FUN_1010_0b0a(iVar1,iVar1 >> 0xf,iVar1,iVar1 >> 0xf);
    lVar4 = FUN_1010_0bb8(uVar3,uVar5,uVar6);
    lVar4 = lVar4 + (ulong)(uint)((DAT_10d8_4d66 + -1) * DAT_10d8_00a4);
    local_8 = (uint)lVar4;
    if (lVar4 < 0) {
      local_8 = 1;
    }
    uVar2 = FUN_1040_031a(100);
    if (local_8 <= uVar2) {
      return 0;
    }
  }
  return 1;
}


