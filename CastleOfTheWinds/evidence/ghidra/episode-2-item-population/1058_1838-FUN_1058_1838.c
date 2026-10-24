// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1058:1838; signature and types are provisional.
// Calls: [KERNEL::LOCALLOCK, KERNEL::LOCALUNLOCK, FUN_1058_2560, FUN_1050_0b7a, FUN_1058_29f8]
// Callers: [FUN_1050_07c0]

undefined2 __stdcall16far
FUN_1058_1838(uint param_1,undefined2 param_2,uint param_3,undefined2 param_4)

{
  undefined2 uVar1;
  undefined1 *puVar2;
  int iVar3;
  undefined2 uVar4;
  int local_e;
  undefined2 local_a;
  
  local_e = 1;
  local_a = 0;
  uVar4 = param_4;
  puVar2 = (undefined1 *)LOCALLOCK();
  if ((param_3 == 0) && ((param_1 & 0x40) == 0)) goto LAB_1058_1881;
  while( true ) {
    if ((param_1 & 1) != 0) {
      param_3 = 0;
    }
    if (((param_1 & 0xc) == 0) || (param_3 != 0)) break;
LAB_1058_1881:
    param_3 = FUN_1058_29f8(param_1,7,0x179,0x32f0,param_2);
    param_3 = param_3 & 0xff;
  }
  *puVar2 = 0xd;
  puVar2[1] = (char)param_3;
  *(uint *)(puVar2 + 8) = *(uint *)(puVar2 + 8) & 0xffbf | 0x80;
  iVar3 = param_3 * 6;
  uVar1 = *(undefined2 *)(iVar3 + 0x194c);
  *(undefined2 *)(puVar2 + 2) = *(undefined2 *)(iVar3 + 0x194a);
  *(undefined2 *)(puVar2 + 4) = uVar1;
  if (param_3 == 0) {
    local_e = 1;
  }
  else if (param_3 != 6) {
    local_e = FUN_1058_2560(param_1,0x10,param_2,param_4);
    if (param_3 != 1) {
      local_a = 8;
    }
    local_e = local_e * 5;
  }
  LOCALUNLOCK(0x1058,param_4,uVar4);
  if ((*(int *)(iVar3 + 0x1948) != 0) &&
     (iVar3 = FUN_1050_0b7a(0,local_a,0,local_e,*(int *)(iVar3 + 0x1948),3,param_4), iVar3 == 0)) {
    return 0;
  }
  return param_4;
}


