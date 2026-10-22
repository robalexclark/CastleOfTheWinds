// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 10c0:0f7a; signature and types are provisional.
// Calls: [FUN_1040_1d70, FUN_10d0_0000, FUN_1060_0808, FUN_10d0_0298, FUN_10c8_0cae]
// Callers: [WNDPROC]

void __cdecl16far FUN_10c0_0f7a(void)

{
  int iVar1;
  int *piVar2;
  int unaff_BP;
  int *piVar3;
  undefined1 local_54 [80];
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  piVar3 = (int *)0x0;
  if (DAT_10d8_4a1a == -1) {
    piVar2 = DAT_10d8_4ef0;
    iVar1 = DAT_10d8_425c;
    if (DAT_10d8_425c == -1) goto LAB_10c0_0fd0;
  }
  else {
    iVar1 = DAT_10d8_4a1a * 0x11;
    if (*(int *)(iVar1 + 0x4c73) == -1) goto LAB_10c0_0fd0;
    piVar2 = (int *)*(undefined2 *)((int)(undefined2 *)&DAT_10d8_4c75 + iVar1);
    iVar1 = *(int *)(iVar1 + 0x4c73);
  }
  piVar3 = (int *)*(undefined2 *)(*piVar2 + iVar1 * 5 + 0x2b);
LAB_10c0_0fd0:
  if (((piVar3 != (int *)0x0) && ((*(byte *)(*piVar3 + 9) & 0x80) != 0)) &&
     (iVar1 = FUN_10c8_0cae(piVar3), iVar1 == -1)) {
    if (DAT_10d8_4dc2 < 8) {
      FUN_1060_0808(0,0,local_54,piVar3);
      FUN_10d0_0298(0,piVar3,local_54);
      FUN_10d0_0000();
    }
    else {
      FUN_1040_1d70(0,0x157,0x404,DAT_10d8_4e8e);
    }
  }
  return;
}


