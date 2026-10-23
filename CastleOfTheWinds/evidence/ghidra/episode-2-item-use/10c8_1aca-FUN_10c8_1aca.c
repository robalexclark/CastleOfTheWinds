// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 10c8:1aca; signature and types are provisional.
// Calls: [FUN_1048_5018, FUN_1060_0808, FUN_1048_4fd4, USER::SETWINDOWTEXT]
// Callers: [FUN_10d0_0298, FUN_10c8_1b54, FUN_10c8_0df2]

void __stdcall16far FUN_10c8_1aca(int param_1)

{
  int *piVar1;
  int iVar2;
  int unaff_BP;
  undefined1 local_a4 [80];
  undefined1 local_54 [80];
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  piVar1 = (int *)*(undefined2 *)((int)(undefined2 *)&DAT_10d8_4c75 + param_1 * 0x11);
  if ((((undefined1 *)&DAT_10d8_4c71)[param_1 * 0x11] & 1) == 0) {
    FUN_1060_0808(0,0,local_54,piVar1);
    iVar2 = *piVar1;
    FUN_1048_4fd4(*(undefined2 *)(iVar2 + 0x16),*(undefined2 *)(iVar2 + 0x14),
                  *(undefined2 *)(iVar2 + 0xe),*(undefined2 *)(iVar2 + 0xc),local_54,0x46,local_a4);
    iVar2 = *piVar1;
    FUN_1048_5018(0,*(undefined2 *)(iVar2 + 0x1a),*(undefined2 *)(iVar2 + 0x18),
                  *(undefined2 *)(iVar2 + 0x12),*(undefined2 *)(iVar2 + 0x10),local_a4,local_54);
    SETWINDOWTEXT(0x1048,local_54);
  }
  return;
}


