// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1020:0bb4; signature and types are provisional.
// Calls: [USER::GETWINDOWWORD]
// Callers: [FUN_1020_0ed0, OBJLISTWNDPROC]

undefined4 __stdcall16far FUN_1020_0bb4(int param_1,int param_2)

{
  int *piVar1;
  long lVar2;
  int iVar3;
  uint uVar4;
  int iVar5;
  undefined2 uVar6;
  undefined2 unaff_CS;
  
  iVar3 = GETWINDOWWORD(unaff_CS,0);
  uVar6 = (undefined2)((ulong)((long)iVar3 * 0x11) >> 0x10);
  iVar3 = (int)((long)iVar3 * 0x11);
  piVar1 = (int *)*(int *)((int)(undefined2 *)&DAT_10f8_4b6f + iVar3);
  if (piVar1 != (int *)0x0) {
    iVar5 = GETWINDOWWORD(0x2cf0,2);
    lVar2 = (ulong)*(byte *)(iVar3 + 0x4b6a) * (ulong)(uint)(iVar5 + param_2 / 0x50);
    uVar6 = (undefined2)((ulong)lVar2 >> 0x10);
    uVar4 = (int)lVar2 + param_1 / 0x50;
    if (uVar4 < *(uint *)(*piVar1 + 0x24)) goto LAB_1020_0c22;
  }
  uVar4 = 0xffff;
LAB_1020_0c22:
  return CONCAT22(uVar6,uVar4);
}


