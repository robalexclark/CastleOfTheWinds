// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1058:0eda; signature and types are provisional.
// Calls: [KERNEL::LOCALLOCK, FUN_1050_0b7a, FUN_1058_29f8, KERNEL::LOCALUNLOCK, FUN_1058_2560]
// Callers: [FUN_1050_07c0]

undefined2 __stdcall16far
FUN_1058_0eda(uint param_1,undefined2 param_2,uint param_3,undefined2 param_4)

{
  undefined2 uVar1;
  undefined1 *puVar2;
  undefined2 uVar3;
  int iVar4;
  undefined2 uVar5;
  undefined2 local_12;
  int local_e;
  int local_c;
  undefined2 local_a;
  int local_8;
  
  local_8 = 0;
  local_a = 0;
  local_12 = 0;
  local_e = 0;
  uVar5 = param_4;
  puVar2 = (undefined1 *)LOCALLOCK();
  if ((param_3 == 0) && ((param_1 & 0x40) == 0)) {
    param_3 = FUN_1058_29f8(param_1,7,0x223,0x32f0,param_2);
    param_3 = param_3 & 0xff;
  }
  if ((param_1 & 1) != 0) {
    param_3 = 1;
  }
  *puVar2 = 0xb;
  puVar2[1] = (char)param_3;
  *(uint *)(puVar2 + 8) = *(uint *)(puVar2 + 8) & 0xffbf | 0x80;
  uVar1 = 0x1058;
  uVar3 = 0x32f0;
  switch(param_3) {
  case 0:
    *(undefined2 *)(puVar2 + 4) = 0;
    *(undefined2 *)(puVar2 + 2) = 0;
    puVar2[9] = puVar2[9] | 1;
    LOCALUNLOCK(0x1058,param_4,uVar5);
    return param_4;
  case 1:
    local_a = 0x38;
    local_8 = 5;
    *(undefined2 *)(puVar2 + 2) = 100;
    *(undefined2 *)(puVar2 + 4) = 0;
    uVar3 = uVar1;
    break;
  case 2:
    *(undefined2 *)(puVar2 + 2) = 1000;
    *(undefined2 *)(puVar2 + 4) = 0;
    local_a = 0x38;
    local_8 = 5;
    local_e = 3;
    iVar4 = FUN_1058_2560(param_1,0xc,param_2,param_4);
    local_c = iVar4 * 5;
    uVar3 = uVar1;
    break;
  case 3:
    *(undefined2 *)(puVar2 + 2) = 0x5dc;
    *(undefined2 *)(puVar2 + 4) = 0;
    local_e = 7;
    uVar3 = 0xe;
    goto LAB_1058_0ffd;
  case 4:
    *(undefined2 *)(puVar2 + 2) = 0x5dc;
    *(undefined2 *)(puVar2 + 4) = 0;
    local_e = 4;
    uVar3 = 0xd;
LAB_1058_0ffd:
    local_8 = 5;
    local_a = 0x38;
    iVar4 = FUN_1058_2560(param_1,uVar3,param_2,param_4);
    local_c = iVar4 * 5;
    local_12 = 8;
    uVar3 = uVar1;
    break;
  case 5:
    *(undefined2 *)(puVar2 + 2) = 2000;
    *(undefined2 *)(puVar2 + 4) = 0;
    local_a = 1;
    local_c = FUN_1058_2560(param_1,0xf,param_2,param_4);
    local_8 = local_c * 5;
    local_e = 2;
    uVar3 = uVar1;
    break;
  case 6:
    *(undefined2 *)(puVar2 + 2) = 15000;
    *(undefined2 *)(puVar2 + 4) = 0;
    local_a = 4;
    local_8 = 0x14;
    uVar3 = uVar1;
  }
  LOCALUNLOCK(uVar3,param_4,uVar5);
  iVar4 = FUN_1050_0b7a(0,0,0,local_8,local_a,3,param_4);
  if ((iVar4 == 0) ||
     ((local_e != 0 && (iVar4 = FUN_1050_0b7a(0,local_12,0,local_c,local_e,3,param_4), iVar4 == 0)))
     ) {
    param_4 = 0;
  }
  return param_4;
}


