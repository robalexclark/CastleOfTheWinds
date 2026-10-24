// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1010:0a38; signature and types are provisional.
// Calls: [KERNEL::DOS3CALL]
// Callers: [FUN_1090_1602, FUN_1090_2662, FUN_1078_59fa, FUN_1090_228a, FUN_1078_4c26, FUN_1090_2096, FUN_1090_2470, FUN_1090_1cb4]

undefined2 __cdecl16far FUN_1010_0a38(undefined1 *param_1)

{
  code *pcVar1;
  undefined1 in_CL;
  undefined1 in_CH;
  undefined1 extraout_DL;
  undefined1 extraout_DL_00;
  undefined1 uVar2;
  undefined1 extraout_DH;
  undefined1 extraout_DH_00;
  undefined1 uVar3;
  int unaff_BP;
  
  if ((DAT_1010_0010 & 1) == 0) {
    pcVar1 = (code *)swi(0x21);
    (*pcVar1)(unaff_BP + 1);
    uVar2 = extraout_DL_00;
    uVar3 = extraout_DH_00;
  }
  else {
    DOS3CALL(0x1010,0x10d8);
    uVar2 = extraout_DL;
    uVar3 = extraout_DH;
  }
  *param_1 = in_CH;
  param_1[1] = in_CL;
  param_1[2] = uVar3;
  param_1[3] = uVar2;
  return 0;
}


