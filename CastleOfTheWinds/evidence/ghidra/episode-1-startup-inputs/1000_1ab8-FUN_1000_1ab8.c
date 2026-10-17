// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1000:1ab8; signature and types are provisional.
// Calls: [USER::MOVEWINDOW]
// Callers: [OPTIONSDLGPROC, FUN_1000_1d32, WNDPROC]

void __stdcall16far FUN_1000_1ab8(int param_1,int param_2)

{
  uint uVar1;
  int iVar2;
  undefined2 unaff_CS;
  undefined2 uVar3;
  undefined2 uVar4;
  
  DAT_10f8_4138 = param_2;
  DAT_10f8_413a = param_1;
  DAT_10f8_412c = DAT_10f8_4128;
  DAT_10f8_412e = param_1;
  if (DAT_10f8_009e == 0) {
    iVar2 = 0;
  }
  else {
    uVar1 = (uint)(DAT_10f8_4134 * 3) >> 1;
    uVar1 = uVar1 - 0x1a & ~-(uint)(uVar1 < 0x1a);
    DAT_10f8_412e = param_1 - (uVar1 + 0x1f);
    iVar2 = uVar1 + 0x1f;
  }
  uVar3 = unaff_CS;
  if (DAT_10f8_4eae != 0) {
    uVar3 = 0x2cf0;
    MOVEWINDOW(unaff_CS,1,DAT_10f8_412e,DAT_10f8_4128,iVar2,0);
  }
  uVar4 = uVar3;
  if (DAT_10f8_4bea != 0) {
    uVar4 = 0x2cf0;
    MOVEWINDOW(uVar3,1,DAT_10f8_412a - param_1,DAT_10f8_4128 - param_2,param_1,param_2);
  }
  if (DAT_10f8_4958 != 0) {
    MOVEWINDOW(uVar4,1,-(param_1 - DAT_10f8_412a),param_2,param_1,0);
  }
  return;
}


