// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1040:1a64; signature and types are provisional.
// Calls: [GDI::CREATEFONTINDIRECT, KERNEL::LSTRCPY]
// Callers: [FUN_1008_18b8, FUN_1008_1b94, HIGHSCOREWNDPROC, FUN_10d0_0782]

void __stdcall16far FUN_1040_1a64(int param_1,int param_2,int param_3)

{
  int *piVar1;
  undefined2 uVar2;
  int iVar3;
  int unaff_BP;
  int *piVar4;
  undefined2 unaff_CS;
  undefined2 unaff_SS;
  int local_36 [4];
  int local_2e;
  undefined1 local_25;
  undefined1 local_24 [32];
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  piVar4 = local_36;
  for (iVar3 = 0x32; iVar3 != 0; iVar3 = iVar3 + -1) {
    piVar1 = piVar4;
    piVar4 = (int *)((int)piVar4 + 1);
    *(undefined1 *)piVar1 = 0;
  }
  if (param_1 != 0) {
    param_3 = -((DAT_10d8_4252 * param_3 + 0x24U) / 0x48);
  }
  local_2e = (-(uint)(param_2 == 0) & 0xfed4) + 700;
  local_25 = 0x12;
  if ((DAT_10d8_4fcf & 2) == 0) {
    uVar2 = 0x1af6;
  }
  else {
    uVar2 = 0x1ae6;
  }
  local_36[0] = param_3;
  LSTRCPY(unaff_CS,uVar2,unaff_CS,local_24);
  CREATEFONTINDIRECT(0x32f0,local_36);
  return;
}


