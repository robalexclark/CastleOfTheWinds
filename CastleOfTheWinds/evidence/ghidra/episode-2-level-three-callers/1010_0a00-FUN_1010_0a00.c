// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1010:0a00; signature and types are provisional.
// Calls: [KERNEL::DOS3CALL]
// Callers: [FUN_1008_18b8, FUN_1008_1b94]

undefined2 __cdecl16far FUN_1010_0a00(undefined1 *param_1)

{
  code *pcVar1;
  undefined1 uVar2;
  undefined2 in_CX;
  undefined1 extraout_DL;
  undefined1 extraout_DL_00;
  undefined1 uVar3;
  undefined1 extraout_DH;
  undefined1 extraout_DH_00;
  undefined1 uVar4;
  int unaff_BP;
  
  if ((DAT_1010_0010 & 1) == 0) {
    pcVar1 = (code *)swi(0x21);
    uVar2 = (*pcVar1)(unaff_BP + 1);
    uVar3 = extraout_DL_00;
    uVar4 = extraout_DH_00;
  }
  else {
    uVar2 = DOS3CALL(0x1010,0x10d8);
    uVar3 = extraout_DL;
    uVar4 = extraout_DH;
  }
  *(undefined2 *)(param_1 + 2) = in_CX;
  param_1[1] = uVar4;
  *param_1 = uVar3;
  param_1[4] = uVar2;
  return 0;
}


