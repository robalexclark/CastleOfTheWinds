// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 10d0:1414; signature and types are provisional.
// Calls: [KERNEL::FREEPROCINSTANCE, USER::INVALIDATERECT, FUN_1040_1d70, USER::DIALOGBOX, FUN_10c8_0c78, KERNEL::MAKEPROCINSTANCE]
// Callers: [WNDPROC]

void __cdecl16far FUN_10d0_1414(void)

{
  int iVar1;
  int *piVar2;
  undefined2 uVar3;
  undefined2 unaff_CS;
  long lVar4;
  undefined2 *local_a;
  
  uVar3 = 0x30e;
  if (DAT_10d8_4a1a == -1) {
    piVar2 = (int *)*(int *)(*DAT_10d8_4ef0 + DAT_10d8_425c * 5 + 0x2b);
    if (piVar2 == (int *)0x0) goto LAB_10d0_1512;
  }
  else {
    iVar1 = DAT_10d8_4a1a * 0x11;
    local_a = (undefined2 *)((int)(undefined2 *)&DAT_10d8_4c66 + iVar1);
    if ((*(int *)(iVar1 + 0x4c73) == -1) ||
       (piVar2 = (int *)*(undefined2 *)
                         (*(int *)(iVar1 + 0x4c73) * 5 +
                          *(int *)*(undefined2 *)((int)(undefined2 *)&DAT_10d8_4c75 + iVar1) + 0x2b)
       , piVar2 == (int *)0x0)) goto LAB_10d0_1512;
    if (((((undefined1 *)&DAT_10d8_4c71)[iVar1] & 1) != 0) && (DAT_10d8_04d2 != -1)) {
      uVar3 = 0x30f;
      goto LAB_10d0_1512;
    }
  }
  if ((*(byte *)(*piVar2 + 8) & 0x20) == 0) {
    DAT_10d8_3d76 = piVar2;
    lVar4 = MAKEPROCINSTANCE(unaff_CS,DAT_10d8_3d38,0x124c);
    if (lVar4 != 0) {
      DIALOGBOX(0x32f0,lVar4,DAT_10d8_4e8e,0x132,0);
      FREEPROCINSTANCE(0x32f0,(int)lVar4);
      if (DAT_10d8_4a1a == -1) {
        FUN_10c8_0c78(DAT_10d8_425c);
      }
      else {
        INVALIDATERECT(0x32f0,1,0,0,*local_a);
      }
    }
    DAT_10d8_3d76 = (int *)0x0;
    return;
  }
  uVar3 = 0x310;
LAB_10d0_1512:
  FUN_1040_1d70(0,0x30d,uVar3,DAT_10d8_4e8e);
  return;
}


