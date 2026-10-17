// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10a0:1106; signature and types are provisional.
// Calls: [FUN_1058_1268, KERNEL::LOCALUNLOCK, FUN_10a0_1326, FUN_1058_1628, KERNEL::LOCALLOCK, FUN_10a0_0868]
// Callers: [FUN_10a0_03aa]

void __stdcall16far FUN_10a0_1106(int param_1,undefined2 param_2)

{
  int iVar1;
  int *piVar2;
  int *piVar3;
  int iVar4;
  int iVar5;
  int iVar6;
  int iVar7;
  
  if (DAT_10f8_4eba != 0) {
    iVar7 = DAT_10f8_4eba;
    piVar2 = (int *)LOCALLOCK();
    iVar1 = *piVar2;
    for (piVar3 = piVar2 + 2; piVar3 < piVar2 + iVar1 + 2; piVar3 = piVar3 + 1) {
      iVar4 = LOCALLOCK(0x2cf0,*piVar3,iVar7);
      iVar6 = ((uint)*(byte *)(iVar4 + 0x16) * 0x40 + (uint)*(byte *)(iVar4 + 0x17)) * 3;
      iVar5 = FUN_1058_1628(param_1,(uint)*(byte *)(iVar4 + 0x17),(uint)*(byte *)(iVar4 + 0x16),
                            iVar4);
      if (iVar5 == 0) {
        if ((*(byte *)(iVar4 + 0xb) & 1) != 0) {
          iVar6 = FUN_1058_1268(*(undefined1 *)(iVar4 + 0x17),*(undefined1 *)(iVar4 + 0x16));
          if (iVar6 != 0) {
            FUN_10a0_1326(0,*(undefined1 *)(iVar4 + 0x17),*(undefined1 *)(iVar4 + 0x16));
          }
          *(byte *)(iVar4 + 0xb) = *(byte *)(iVar4 + 0xb) & 0xfe;
        }
      }
      else {
        FUN_10a0_0868((*(byte *)(iVar6 + 0xce3) & 2) == 0 | -(param_1 != 0) & 4U,param_2,
                      iVar6 + 0xce2);
      }
      LOCALUNLOCK(0x1058,*piVar3);
    }
    LOCALUNLOCK(0x2cf0,DAT_10f8_4eba);
  }
  return;
}


