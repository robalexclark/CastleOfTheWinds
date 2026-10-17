// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1070:0900; signature and types are provisional.
// Calls: [FUN_1070_2a26, KERNEL::LOCALUNLOCK, FUN_1070_258e, KERNEL::LOCALLOCK, FUN_1068_0b7c]
// Callers: [FUN_1068_07c2]

int * __stdcall16far FUN_1070_0900(uint param_1,undefined2 param_2,uint param_3,int *param_4)

{
  undefined2 uVar1;
  undefined1 *puVar2;
  int iVar3;
  int *piVar4;
  int local_8;
  
  local_8 = 1;
  piVar4 = param_4;
  puVar2 = (undefined1 *)LOCALLOCK();
  if ((param_1 & 1) == 0) {
    if ((param_1 & 8) != 0) {
      param_3 = 2;
    }
  }
  else {
    param_3 = 1;
  }
  if ((param_3 == 0) && ((param_1 & 0x40) == 0)) goto LAB_1070_094f;
  for (; ((param_1 & 4) != 0 && (param_3 < 2)); param_3 = param_3 & 0xff) {
LAB_1070_094f:
    param_3 = FUN_1070_2a26(param_1,8,0x171,0x2cf0,param_2);
  }
  *puVar2 = 0xc;
  puVar2[1] = (undefined1)param_3;
  iVar3 = param_3 * 6;
  uVar1 = *(undefined2 *)(iVar3 + 0xa2b);
  *(undefined2 *)(puVar2 + 2) = *(undefined2 *)(iVar3 + 0xa29);
  *(undefined2 *)(puVar2 + 4) = uVar1;
  *(uint *)(puVar2 + 8) = *(uint *)(puVar2 + 8) & 0xffbf | 0x80;
  if (param_3 == 2) {
    local_8 = FUN_1070_258e(param_1,0xc,param_2,param_4);
    local_8 = local_8 * 5;
    *(uint *)(puVar2 + 8) = *(uint *)(puVar2 + 8) & 0xffbf | 0x80;
  }
  if (param_3 == 0) {
    puVar2[9] = puVar2[9] | 1;
  }
  LOCALUNLOCK(0x1070,param_4,piVar4);
  piVar4 = param_4;
  if (*(int *)(iVar3 + 0xa27) != 0) {
    iVar3 = FUN_1068_0b7c(0,0,0,local_8,*(int *)(iVar3 + 0xa27),3,param_4);
    piVar4 = (int *)0x0;
    if (((iVar3 != 0) && (piVar4 = param_4, param_3 != 2)) && (param_3 != 1)) {
      *(uint *)(*param_4 + 8) = *(uint *)(*param_4 + 8) & 0xfbff | 0x200;
    }
  }
  return piVar4;
}


