// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1070:10e4; signature and types are provisional.
// Calls: [FUN_1070_2a26, KERNEL::LOCALUNLOCK, FUN_1058_0314, FUN_1070_258e, KERNEL::LOCALLOCK, FUN_1068_0b7c]
// Callers: [FUN_1068_07c2]

int * __stdcall16far FUN_1070_10e4(uint param_1,int param_2,uint param_3,int *param_4)

{
  undefined1 *puVar1;
  int iVar2;
  uint uVar3;
  int iVar4;
  undefined2 uVar5;
  int *piVar6;
  int local_8;
  
  local_8 = 0;
  piVar6 = param_4;
  puVar1 = (undefined1 *)LOCALLOCK();
  if ((param_3 == 0) && ((param_1 & 0x40) == 0)) {
    param_3 = FUN_1070_2a26(param_1,9,0x20c,0x2cf0,param_2);
    param_3 = param_3 & 0xff;
  }
  *puVar1 = 9;
  puVar1[1] = (undefined1)param_3;
  iVar2 = param_3 * 8;
  uVar5 = *(undefined2 *)(iVar2 + 0x1292);
  *(undefined2 *)(puVar1 + 2) = *(undefined2 *)(iVar2 + 0x1290);
  *(undefined2 *)(puVar1 + 4) = uVar5;
  if (puVar1[1] == '\0') {
    puVar1[9] = puVar1[9] | 1;
    uVar5 = 0x1070;
  }
  else {
    *(uint *)(puVar1 + 8) = *(uint *)(puVar1 + 8) & 0xffbf | 0x80;
    uVar5 = 0x1070;
    if ((*(int *)(iVar2 + 0x128e) == 0) && (uVar5 = 0x1070, (param_1 & 1) == 0)) {
      uVar5 = 0x1070;
      if ((param_1 & 0xc) == 0) {
        uVar5 = 0x1058;
        uVar3 = FUN_1058_0314(100);
        if ((uint)((param_2 + 10) * 2) <= uVar3) goto LAB_1070_11a9;
      }
      local_8 = FUN_1070_258e(param_1,0xf,param_2,param_4);
      local_8 = local_8 * 5;
    }
  }
LAB_1070_11a9:
  LOCALUNLOCK(uVar5,param_4,piVar6);
  iVar4 = FUN_1068_0b7c(0,0,0,*(undefined2 *)(iVar2 + 0x128c),0x38,3,param_4);
  if ((iVar4 != 0) &&
     ((local_8 == 0 || (iVar4 = FUN_1068_0b7c(0,0,0,local_8,3,3,param_4), iVar4 != 0)))) {
    if (*(int *)(iVar2 + 0x128e) != 0) {
      iVar2 = FUN_1068_0b7c(0,0,0,1,*(undefined2 *)(iVar2 + 0x128e),3,param_4);
      if (iVar2 == 0) {
        return (int *)0x0;
      }
      *(uint *)(*param_4 + 8) = *(uint *)(*param_4 + 8) & 0xfbff | 0x200;
    }
    if (param_3 != 8) {
      return param_4;
    }
    iVar2 = FUN_1068_0b7c(0,0,0,1,0x23,3,param_4);
    if (((iVar2 != 0) && (iVar2 = FUN_1068_0b7c(0,0,0,1,0x24,3,param_4), iVar2 != 0)) &&
       (iVar2 = FUN_1068_0b7c(0,0,0,1,0x25,3,param_4), iVar2 != 0)) {
      return param_4;
    }
  }
  return (int *)0x0;
}


