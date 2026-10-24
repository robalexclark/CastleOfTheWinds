// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1058:10e4; signature and types are provisional.
// Calls: [KERNEL::LOCALLOCK, FUN_1050_0b7a, FUN_1058_29f8, FUN_1040_031a, KERNEL::LOCALUNLOCK, FUN_1058_2560]
// Callers: [FUN_1050_07c0]

int * __stdcall16far FUN_1058_10e4(uint param_1,int param_2,uint param_3,int *param_4)

{
  undefined1 *puVar1;
  int iVar2;
  uint uVar3;
  int iVar4;
  uint uVar5;
  undefined2 uVar6;
  int *piVar7;
  int local_8;
  
  local_8 = 0;
  piVar7 = param_4;
  puVar1 = (undefined1 *)LOCALLOCK();
  if ((param_3 == 0) && ((param_1 & 0x40) == 0)) {
    param_3 = FUN_1058_29f8(param_1,9,0x20c,0x32f0,param_2);
    param_3 = param_3 & 0xff;
  }
  *puVar1 = 9;
  puVar1[1] = (undefined1)param_3;
  iVar2 = param_3 * 8;
  uVar6 = *(undefined2 *)(iVar2 + 0x1292);
  *(undefined2 *)(puVar1 + 2) = *(undefined2 *)(iVar2 + 0x1290);
  *(undefined2 *)(puVar1 + 4) = uVar6;
  if (puVar1[1] == '\0') {
    puVar1[9] = puVar1[9] | 1;
    uVar6 = 0x1058;
  }
  else {
    *(uint *)(puVar1 + 8) = *(uint *)(puVar1 + 8) & 0xffbf | 0x80;
    uVar6 = 0x1058;
    if ((*(int *)(iVar2 + 0x128e) == 0) && (uVar6 = 0x1058, (param_1 & 1) == 0)) {
      uVar6 = 0x1058;
      if ((param_1 & 0xc) == 0) {
        uVar6 = 0x1040;
        uVar3 = FUN_1040_031a(100);
        uVar5 = (param_2 + 10) * 2;
        if (uVar5 < uVar3 || uVar5 - uVar3 == 0) goto LAB_1058_11a9;
      }
      local_8 = FUN_1058_2560(param_1,0xf,param_2,param_4);
      local_8 = local_8 * 5;
    }
  }
LAB_1058_11a9:
  LOCALUNLOCK(uVar6,param_4,piVar7);
  iVar4 = FUN_1050_0b7a(0,0,0,*(undefined2 *)(iVar2 + 0x128c),0x38,3,param_4);
  if ((iVar4 != 0) &&
     ((local_8 == 0 || (iVar4 = FUN_1050_0b7a(0,0,0,local_8,3,3,param_4), iVar4 != 0)))) {
    if (*(int *)(iVar2 + 0x128e) != 0) {
      iVar2 = FUN_1050_0b7a(0,0,0,1,*(undefined2 *)(iVar2 + 0x128e),3,param_4);
      if (iVar2 == 0) {
        return (int *)0x0;
      }
      *(uint *)(*param_4 + 8) = *(uint *)(*param_4 + 8) & 0xfbff | 0x200;
    }
    if (param_3 != 8) {
      return param_4;
    }
    iVar2 = FUN_1050_0b7a(0,0,0,1,0x23,3,param_4);
    if (((iVar2 != 0) && (iVar2 = FUN_1050_0b7a(0,0,0,1,0x24,3,param_4), iVar2 != 0)) &&
       (iVar2 = FUN_1050_0b7a(0,0,0,1,0x25,3,param_4), iVar2 != 0)) {
      return param_4;
    }
  }
  return (int *)0x0;
}


