// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1020:0e2e; signature and types are provisional.
// Calls: [FUN_1070_01c6, FUN_1060_0808, FUN_1050_06d2, FUN_1030_00ca, FUN_1050_0162, FUN_10d0_049e, FUN_1070_1afa, FUN_1088_135c, FUN_1030_0298]
// Callers: [FUN_1020_04a4]

void __cdecl16far FUN_1020_0e2e(void)

{
  uint uVar1;
  int iVar2;
  undefined2 uVar3;
  int unaff_BP;
  int *piVar4;
  undefined1 local_106 [256];
  undefined2 local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  piVar4 = (int *)0x0;
  uVar1 = (uint)*(byte *)(((uint)DAT_10d8_4e22 * 0x40 + (uint)DAT_10d8_4e23) * 3 + 0xcf4);
  if (uVar1 != 0) {
    piVar4 = (int *)*(undefined2 *)(*(int *)((undefined2 *)&DAT_10d8_4a66)[uVar1] + 2);
  }
  if ((piVar4 == (int *)0x0) || (*(int *)(*piVar4 + 0x24) == 0)) {
    uVar3 = 0x1dc;
  }
  else {
    if (*(int *)(*DAT_10d8_4ef0 + 0x4e) == 0) {
      local_6 = *(undefined2 *)(*(int *)(*piVar4 + 0x24) * 5 + *piVar4 + 0x26);
      FUN_1050_06d2(0xffff,piVar4,local_6);
      iVar2 = FUN_1050_0162(1,7,DAT_10d8_4ef0,local_6);
      if (iVar2 == 0) {
        FUN_1050_0162(1,0xffff,piVar4,local_6);
        return;
      }
      FUN_1060_0808(0,0,local_106,local_6);
      FUN_1030_00ca(0,local_106);
      iVar2 = FUN_1070_1afa(*(undefined2 *)((undefined2 *)&DAT_10d8_4a66)[uVar1]);
      if (iVar2 != 0) {
        FUN_1070_01c6(uVar1);
        *(undefined1 *)(((uint)DAT_10d8_4e22 * 0x40 + (uint)DAT_10d8_4e23) * 3 + 0xcf4) = 0;
      }
      FUN_1088_135c(1,DAT_10d8_4e23,DAT_10d8_4e22);
      FUN_10d0_049e();
      return;
    }
    uVar3 = 0x2e1;
  }
  FUN_1030_0298(0,uVar3);
  return;
}


