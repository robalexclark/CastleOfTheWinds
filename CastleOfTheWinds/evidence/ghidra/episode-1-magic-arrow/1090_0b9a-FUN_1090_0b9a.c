// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1090:0b9a; signature and types are provisional.
// Calls: [FUN_1090_0874, KERNEL::LOCALUNLOCK, FUN_1090_14b2, FUN_1058_0314, KERNEL::LOCALLOCK, FUN_10a0_1418, FUN_1058_1178]
// Callers: [FUN_1090_07a4]

undefined2 __stdcall16far
FUN_1090_0b9a(undefined2 param_1,undefined2 param_2,undefined2 param_3,int param_4,int *param_5)

{
  undefined1 uVar1;
  undefined1 uVar2;
  uint uVar3;
  int iVar4;
  int iVar5;
  undefined2 uVar6;
  int *piVar7;
  
  uVar6 = 0x2cf0;
  piVar7 = param_5;
  iVar4 = LOCALLOCK();
  uVar1 = *(undefined1 *)(iVar4 + 0x16);
  uVar2 = *(undefined1 *)(iVar4 + 0x17);
  if (param_4 == 1) {
    uVar6 = 0x1058;
    iVar5 = FUN_1058_1178(uVar2,uVar1,DAT_10f8_4d1d,DAT_10f8_4d1c);
    if (((*(uint *)(iVar4 + 0x10) <= DAT_10f8_3cfc) &&
        (((*(uint *)(iVar4 + 0x10) < DAT_10f8_3cfc || (*(uint *)(iVar4 + 0xe) < DAT_10f8_3cfa)) &&
         ((*(byte *)(iVar4 + 10) & 1) != 0)))) && (iVar5 == 1)) {
      uVar6 = 0x1058;
      iVar5 = FUN_1058_0314(2);
      if (iVar5 != 0) {
        *(undefined1 *)(*param_5 + 0x1a) = 0;
        FUN_1090_14b2(iVar4);
        FUN_10a0_1418(uVar2,uVar1,iVar4);
        uVar3 = DAT_10f8_3cfc;
        if ((*(uint *)(iVar4 + 0x10) <= DAT_10f8_3cfc) &&
           ((*(uint *)(iVar4 + 0x10) < DAT_10f8_3cfc || (*(uint *)(iVar4 + 0xe) < DAT_10f8_3cfa))))
        {
          *(uint *)(iVar4 + 0xe) = DAT_10f8_3cfa;
          *(uint *)(iVar4 + 0x10) = uVar3;
        }
        LOCALUNLOCK(0x10a0,param_5);
        return 0;
      }
    }
  }
  LOCALUNLOCK(uVar6,param_5,piVar7);
  uVar6 = FUN_1090_0874(param_1,param_2,param_3,param_4,param_5);
  return uVar6;
}


