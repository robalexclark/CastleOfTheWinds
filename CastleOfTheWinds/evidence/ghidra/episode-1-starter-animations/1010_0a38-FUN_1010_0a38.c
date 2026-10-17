// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1010:0a38; signature and types are provisional.
// Calls: [KERNEL::DOS3CALL]
// Callers: [FUN_10a8_1cb4, FUN_10a8_1602, FUN_10a8_2470, FUN_10a8_228a, FUN_10a8_2096]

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
    DOS3CALL(0x1010,0x10f8);
    uVar2 = extraout_DL;
    uVar3 = extraout_DH;
  }
  *param_1 = in_CH;
  param_1[1] = in_CL;
  param_1[2] = uVar3;
  param_1[3] = uVar2;
  return 0;
}


