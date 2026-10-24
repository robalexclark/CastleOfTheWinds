// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1078:1964; signature and types are provisional.
// Calls: [FUN_1088_144e, FUN_1078_3672, KERNEL::LOCALLOCK, FUN_1040_1176, KERNEL::LOCALUNLOCK, FUN_1040_031a, FUN_1078_1142]
// Callers: [FUN_1078_0ed4]

undefined2 __stdcall16far
FUN_1078_1964(undefined2 param_1,undefined2 param_2,undefined2 param_3,int param_4,int *param_5)

{
  undefined1 uVar1;
  undefined1 uVar2;
  uint uVar3;
  int iVar4;
  int iVar5;
  undefined2 uVar6;
  int *piVar7;
  
  uVar6 = 0x32f0;
  piVar7 = param_5;
  iVar4 = LOCALLOCK();
  uVar1 = *(undefined1 *)(iVar4 + 0x16);
  uVar2 = *(undefined1 *)(iVar4 + 0x17);
  if (param_4 == 1) {
    uVar6 = 0x1040;
    iVar5 = FUN_1040_1176(uVar2,uVar1,DAT_10d8_4e23,DAT_10d8_4e22);
    if (((*(uint *)(iVar4 + 0x10) <= DAT_10d8_3d0c) &&
        (((*(uint *)(iVar4 + 0x10) < DAT_10d8_3d0c || (*(uint *)(iVar4 + 0xe) < DAT_10d8_3d0a)) &&
         ((*(byte *)(iVar4 + 10) & 1) != 0)))) && (iVar5 == 1)) {
      uVar6 = 0x1040;
      iVar5 = FUN_1040_031a(2);
      if (iVar5 != 0) {
        *(undefined1 *)(*param_5 + 0x1a) = 0;
        FUN_1078_3672(iVar4);
        FUN_1088_144e(uVar2,uVar1,iVar4);
        uVar3 = DAT_10d8_3d0c;
        if ((*(uint *)(iVar4 + 0x10) <= DAT_10d8_3d0c) &&
           ((*(uint *)(iVar4 + 0x10) < DAT_10d8_3d0c || (*(uint *)(iVar4 + 0xe) < DAT_10d8_3d0a))))
        {
          *(uint *)(iVar4 + 0xe) = DAT_10d8_3d0a;
          *(uint *)(iVar4 + 0x10) = uVar3;
        }
        LOCALUNLOCK(0x1088,param_5);
        return 0;
      }
    }
  }
  LOCALUNLOCK(uVar6,param_5,piVar7);
  uVar6 = FUN_1078_1142(param_1,param_2,param_3,param_4,param_5);
  return uVar6;
}


