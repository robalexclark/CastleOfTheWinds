// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1088:113c; signature and types are provisional.
// Calls: [FUN_1088_089e, FUN_1040_1266, KERNEL::LOCALUNLOCK, FUN_1040_1626, KERNEL::LOCALLOCK, FUN_1088_135c]
// Callers: [FUN_1088_03e0]

void __stdcall16far FUN_1088_113c(int param_1,undefined2 param_2)

{
  int iVar1;
  int *piVar2;
  int *piVar3;
  int iVar4;
  int iVar5;
  int iVar6;
  int iVar7;
  
  if (DAT_10d8_4fd2 != 0) {
    iVar7 = DAT_10d8_4fd2;
    piVar2 = (int *)LOCALLOCK();
    iVar1 = *piVar2;
    for (piVar3 = piVar2 + 2; piVar3 < piVar2 + iVar1 + 2; piVar3 = piVar3 + 1) {
      iVar4 = LOCALLOCK(0x32f0,*piVar3,iVar7);
      iVar6 = ((uint)*(byte *)(iVar4 + 0x16) * 0x40 + (uint)*(byte *)(iVar4 + 0x17)) * 3;
      iVar5 = FUN_1040_1626(param_1,(uint)*(byte *)(iVar4 + 0x17),(uint)*(byte *)(iVar4 + 0x16),
                            iVar4);
      if (iVar5 == 0) {
        if ((*(byte *)(iVar4 + 0xb) & 1) != 0) {
          iVar6 = FUN_1040_1266(*(undefined1 *)(iVar4 + 0x17),*(undefined1 *)(iVar4 + 0x16));
          if (iVar6 != 0) {
            FUN_1088_135c(0,*(undefined1 *)(iVar4 + 0x17),*(undefined1 *)(iVar4 + 0x16));
          }
          *(byte *)(iVar4 + 0xb) = *(byte *)(iVar4 + 0xb) & 0xfe;
        }
      }
      else {
        FUN_1088_089e((*(byte *)(iVar6 + 0xcf3) & 2) == 0 | -(param_1 != 0) & 4U,param_2,
                      iVar6 + 0xcf2);
      }
      LOCALUNLOCK(0x1040,*piVar3);
    }
    LOCALUNLOCK(0x32f0,DAT_10d8_4fd2);
  }
  return;
}


