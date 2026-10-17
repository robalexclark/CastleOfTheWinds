// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1028:0464; signature and types are provisional.
// Calls: [FUN_1028_058c, USER::SETSCROLLPOS]
// Callers: [FUN_1028_07a4, FUN_1098_0ba6, FUN_1028_0000]

void __stdcall16far FUN_1028_0464(int param_1,int param_2,int param_3)

{
  byte bVar1;
  byte bVar2;
  uint uVar3;
  uint uVar4;
  undefined2 unaff_CS;
  undefined2 uVar5;
  
  DAT_10d8_4e24 = DAT_10d8_4e22;
  DAT_10d8_4e25 = DAT_10d8_4e23;
  bVar1 = (byte)param_3;
  bVar2 = (byte)param_2;
  if (((DAT_10d8_00b4 != 0) && ((*(byte *)((param_3 * 0x40 + param_2) * 3 + 0xcf3) & 0x20) != 0)) &&
     ((param_1 != 0 ||
      ((*(byte *)(((uint)DAT_10d8_4e22 * 0x40 + (uint)DAT_10d8_4e23) * 3 + 0xcf3) & 0x20) == 0)))) {
    DAT_10d8_4e22 = bVar1;
    DAT_10d8_4e23 = bVar2;
    FUN_1028_058c(param_2,param_3);
    bVar1 = DAT_10d8_4e22;
    bVar2 = DAT_10d8_4e23;
  }
  DAT_10d8_4e23 = bVar2;
  DAT_10d8_4e22 = bVar1;
  uVar3 = (uint)DAT_10d8_4e23;
  if ((uVar3 < (uint)(DAT_10d8_0244 + DAT_10d8_3d92)) ||
     (uVar5 = unaff_CS, (uint)(DAT_10d8_4ee4 - DAT_10d8_0244) < uVar3)) {
    uVar3 = uVar3 - DAT_10d8_0248;
    if ((int)uVar3 < 0) {
      uVar3 = 0;
    }
    uVar4 = DAT_10d8_038a - DAT_10d8_4a64;
    DAT_10d8_3d92 = (uVar3 - uVar4 & -(uint)(uVar3 < uVar4)) + uVar4;
    DAT_10d8_4ee4 = DAT_10d8_3d92 + DAT_10d8_4a64;
    uVar5 = 0x32f0;
    SETSCROLLPOS(unaff_CS,1,DAT_10d8_3d92,0);
  }
  uVar3 = (uint)DAT_10d8_4e22;
  if ((uVar3 < (uint)(DAT_10d8_4cee + DAT_10d8_0242)) ||
     ((uint)(DAT_10d8_3d06 - DAT_10d8_0242) < uVar3)) {
    uVar3 = uVar3 - DAT_10d8_0246;
    if ((int)uVar3 < 0) {
      uVar3 = 0;
    }
    uVar4 = DAT_10d8_0388 - DAT_10d8_4e6e;
    DAT_10d8_4cee = (uVar3 - uVar4 & -(uint)(uVar3 < uVar4)) + uVar4;
    DAT_10d8_3d06 = DAT_10d8_4cee + DAT_10d8_4e6e;
    SETSCROLLPOS(uVar5,1,DAT_10d8_4cee,1);
  }
  return;
}


