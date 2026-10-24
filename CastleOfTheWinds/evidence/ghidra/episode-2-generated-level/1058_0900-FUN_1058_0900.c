// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1058:0900; signature and types are provisional.
// Calls: [FUN_1050_0b7a, FUN_1058_2560, FUN_1058_29f8, KERNEL::LOCALLOCK, KERNEL::LOCALUNLOCK]
// Callers: [FUN_1050_07c0]

int * __stdcall16far FUN_1058_0900(uint param_1,undefined2 param_2,uint param_3,int *param_4)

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
  if ((param_3 == 0) && ((param_1 & 0x40) == 0)) goto LAB_1058_094f;
  for (; ((param_1 & 4) != 0 && (param_3 < 2)); param_3 = param_3 & 0xff) {
LAB_1058_094f:
    param_3 = FUN_1058_29f8(param_1,8,0x171,0x32f0,param_2);
  }
  *puVar2 = 0xc;
  puVar2[1] = (undefined1)param_3;
  iVar3 = param_3 * 6;
  uVar1 = *(undefined2 *)(iVar3 + 0xa2b);
  *(undefined2 *)(puVar2 + 2) = *(undefined2 *)(iVar3 + 0xa29);
  *(undefined2 *)(puVar2 + 4) = uVar1;
  *(uint *)(puVar2 + 8) = *(uint *)(puVar2 + 8) & 0xffbf | 0x80;
  if (param_3 == 2) {
    local_8 = FUN_1058_2560(param_1,0xc,param_2,param_4);
    local_8 = local_8 * 5;
    *(uint *)(puVar2 + 8) = *(uint *)(puVar2 + 8) & 0xffbf | 0x80;
  }
  if (param_3 == 0) {
    puVar2[9] = puVar2[9] | 1;
  }
  LOCALUNLOCK(0x1058,param_4,piVar4);
  piVar4 = param_4;
  if (*(int *)(iVar3 + 0xa27) != 0) {
    iVar3 = FUN_1050_0b7a(0,0,0,local_8,*(int *)(iVar3 + 0xa27),3,param_4);
    piVar4 = (int *)0x0;
    if (((iVar3 != 0) && (piVar4 = param_4, param_3 != 2)) && (param_3 != 1)) {
      *(uint *)(*param_4 + 8) = *(uint *)(*param_4 + 8) & 0xfbff | 0x200;
    }
  }
  return piVar4;
}


