// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1008:35c6; signature and types are provisional.
// Calls: [FUN_1000_1e7a, FUN_1040_16b4, FUN_1030_0298, FUN_1008_27ba, FUN_1040_16e2, FUN_1008_29e6]
// Callers: [DUNGEONWNDPROC, FUN_1098_0ba6]

void __cdecl16far FUN_1008_35c6(void)

{
  uint uVar1;
  uint uVar2;
  undefined2 uVar3;
  int in_DX;
  int extraout_DX;
  int iVar4;
  int iVar5;
  
  iVar5 = 0;
  if ((char)DAT_10d8_4e94 != '\0') {
    if ((DAT_10d8_4fcf & 1) == 0) {
      FUN_1030_0298(1,0x1c9);
      in_DX = extraout_DX;
    }
    iVar5 = FUN_1008_27ba();
  }
  uVar1 = FUN_1040_16b4();
  iVar4 = in_DX;
  uVar2 = FUN_1040_16e2();
  DAT_10d8_0752 = uVar2 + uVar1;
  DAT_10d8_0754 = iVar4 + in_DX + (uint)CARRY2(uVar2,uVar1);
  if ((DAT_10d8_4fcf & 1) == 0) {
    uVar3 = 5;
  }
  else {
    uVar3 = 6;
  }
  FUN_1000_1e7a(uVar3);
  if (iVar5 != 0) {
    FUN_1008_29e6();
  }
  return;
}


