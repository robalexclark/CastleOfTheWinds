// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1000:1a9c; signature and types are provisional.
// Calls: [USER::MOVEWINDOW]
// Callers: [FUN_1000_1d16, OPTIONSDLGPROC, WNDPROC]

void __stdcall16far FUN_1000_1a9c(int param_1,int param_2)

{
  uint uVar1;
  int iVar2;
  undefined2 unaff_CS;
  undefined2 uVar3;
  undefined2 uVar4;
  
  DAT_10d8_423e = param_2;
  DAT_10d8_4240 = param_1;
  DAT_10d8_4232 = DAT_10d8_422e;
  DAT_10d8_4234 = param_1;
  if (DAT_10d8_009e == 0) {
    iVar2 = 0;
  }
  else {
    uVar1 = (uint)(DAT_10d8_423a * 3) >> 1;
    uVar1 = uVar1 - 0x1a & ~-(uint)(uVar1 < 0x1a);
    DAT_10d8_4234 = param_1 - (uVar1 + 0x1f);
    iVar2 = uVar1 + 0x1f;
  }
  uVar3 = unaff_CS;
  if (DAT_10d8_4fc6 != 0) {
    uVar3 = 0x32f0;
    MOVEWINDOW(unaff_CS,1,DAT_10d8_4234,DAT_10d8_422e,iVar2,0);
  }
  uVar4 = uVar3;
  if (DAT_10d8_4cf0 != 0) {
    uVar4 = 0x32f0;
    MOVEWINDOW(uVar3,1,DAT_10d8_4230 - param_1,DAT_10d8_422e - param_2,param_1,param_2);
  }
  if (DAT_10d8_4a5e != 0) {
    MOVEWINDOW(uVar4,1,-(param_1 - DAT_10d8_4230),param_2,param_1,0);
  }
  return;
}


