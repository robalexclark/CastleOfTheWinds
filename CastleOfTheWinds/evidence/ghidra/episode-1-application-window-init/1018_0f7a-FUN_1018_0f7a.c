// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1018:0f7a; signature and types are provisional.
// Calls: [FUN_1020_0cac, FUN_1078_0808, FUN_1028_0000, FUN_1028_0298, FUN_1058_1d72]
// Callers: [WNDPROC]

void __cdecl16far FUN_1018_0f7a(void)

{
  int iVar1;
  int *piVar2;
  int unaff_BP;
  int *piVar3;
  undefined1 local_54 [80];
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  piVar3 = (int *)0x0;
  if (DAT_10f8_4914 == -1) {
    piVar2 = DAT_10f8_4dea;
    iVar1 = DAT_10f8_4156;
    if (DAT_10f8_4156 == -1) goto LAB_1018_0fd0;
  }
  else {
    iVar1 = DAT_10f8_4914 * 0x11;
    if (*(int *)(iVar1 + 0x4b6d) == -1) goto LAB_1018_0fd0;
    piVar2 = (int *)*(undefined2 *)((int)(undefined2 *)&DAT_10f8_4b6f + iVar1);
    iVar1 = *(int *)(iVar1 + 0x4b6d);
  }
  piVar3 = (int *)*(undefined2 *)(*piVar2 + iVar1 * 5 + 0x2b);
LAB_1018_0fd0:
  if (((piVar3 != (int *)0x0) && ((*(byte *)(*piVar3 + 9) & 0x80) != 0)) &&
     (iVar1 = FUN_1020_0cac(piVar3), iVar1 == -1)) {
    if (DAT_10f8_4cbc < 8) {
      FUN_1078_0808(0,0,local_54,piVar3);
      FUN_1028_0298(0,piVar3,local_54);
      FUN_1028_0000();
    }
    else {
      FUN_1058_1d72(0,0x157,0x404,DAT_10f8_4d88);
    }
  }
  return;
}


