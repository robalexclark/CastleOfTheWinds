// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1028:143a; signature and types are provisional.
// Calls: [KERNEL::FREEPROCINSTANCE, USER::INVALIDATERECT, USER::DIALOGBOX, FUN_1058_1d72, FUN_1020_0c76, KERNEL::MAKEPROCINSTANCE]
// Callers: [WNDPROC]

void __cdecl16far FUN_1028_143a(void)

{
  int iVar1;
  int *piVar2;
  undefined2 uVar3;
  undefined2 unaff_CS;
  long lVar4;
  undefined2 *local_a;
  
  uVar3 = 0x30e;
  if (DAT_10f8_4914 == -1) {
    piVar2 = (int *)*(int *)(*DAT_10f8_4dea + DAT_10f8_4156 * 5 + 0x2b);
    if (piVar2 == (int *)0x0) goto LAB_1028_1538;
  }
  else {
    iVar1 = DAT_10f8_4914 * 0x11;
    local_a = (undefined2 *)((undefined1 *)&DAT_10f8_4b60 + iVar1);
    if ((*(int *)(iVar1 + 0x4b6d) == -1) ||
       (piVar2 = (int *)*(undefined2 *)
                         (*(int *)(iVar1 + 0x4b6d) * 5 +
                          *(int *)*(undefined2 *)((int)(undefined2 *)&DAT_10f8_4b6f + iVar1) + 0x2b)
       , piVar2 == (int *)0x0)) goto LAB_1028_1538;
    if (((((undefined1 *)&DAT_10f8_4b6b)[iVar1] & 1) != 0) && (DAT_10f8_05ae != -1)) {
      uVar3 = 0x30f;
      goto LAB_1028_1538;
    }
  }
  if ((*(byte *)(*piVar2 + 8) & 0x20) == 0) {
    DAT_10f8_3d66 = piVar2;
    lVar4 = MAKEPROCINSTANCE(unaff_CS,DAT_10f8_3d28,0x1236);
    if (lVar4 != 0) {
      DIALOGBOX(0x2cf0,lVar4,DAT_10f8_4d88,0x132,0);
      FREEPROCINSTANCE(0x2cf0,(int)lVar4);
      if (DAT_10f8_4914 == -1) {
        FUN_1020_0c76(DAT_10f8_4156);
      }
      else {
        INVALIDATERECT(0x2cf0,1,0,0,*local_a);
      }
    }
    DAT_10f8_3d66 = (int *)0x0;
    return;
  }
  uVar3 = 0x310;
LAB_1028_1538:
  FUN_1058_1d72(0,0x30d,uVar3,DAT_10f8_4d88);
  return;
}


