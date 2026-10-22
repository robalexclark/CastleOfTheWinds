// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1010:0846; signature and types are provisional.
// Calls: [KERNEL::DOS3CALL, FUN_1010_201c]
// Callers: [FUN_1038_0c6c, WNDPROC]

void __cdecl16far FUN_1010_0846(undefined2 *param_1)

{
  code *pcVar1;
  undefined2 uVar2;
  uint in_CX;
  uint uVar3;
  uint extraout_DX;
  uint extraout_DX_00;
  uint uVar4;
  undefined1 extraout_DH;
  undefined1 extraout_DH_00;
  undefined1 uVar6;
  uint extraout_DX_01;
  uint extraout_DX_02;
  uint uVar5;
  int unaff_BP;
  char in_stack_0000ffec;
  
  if ((DAT_1010_0010 & 1) == 0) {
    pcVar1 = (code *)swi(0x21);
    (*pcVar1)(0x10d8,unaff_BP + 1);
    uVar4 = extraout_DX_00;
  }
  else {
    DOS3CALL(0x1010);
    uVar4 = extraout_DX;
  }
  uVar3 = in_CX;
  if ((DAT_1010_0010 & 1) == 0) {
    pcVar1 = (code *)swi(0x21);
    (*pcVar1)();
    uVar6 = extraout_DH_00;
  }
  else {
    DOS3CALL(0x1010);
    uVar6 = extraout_DH;
  }
  if ((DAT_1010_0010 & 1) == 0) {
    pcVar1 = (code *)swi(0x21);
    (*pcVar1)(uVar3 >> 8,uVar3 & 0xff,uVar6);
    uVar5 = extraout_DX_02;
  }
  else {
    in_stack_0000ffec = '\x10';
    DOS3CALL(0x1010,uVar3 >> 8);
    uVar5 = extraout_DX_01;
  }
  if ((uVar4 != uVar5) && (in_stack_0000ffec == '\x17')) {
    uVar3 = in_CX;
    uVar5 = uVar4;
  }
  uVar2 = FUN_1010_201c(uVar3 - 0x7bc,uVar5 >> 8,uVar5 & 0xff);
  if (param_1 != (undefined2 *)0x0) {
    param_1[1] = uVar5;
    *param_1 = uVar2;
  }
  return;
}


