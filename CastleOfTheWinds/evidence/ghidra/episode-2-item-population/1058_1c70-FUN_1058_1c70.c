// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1058:1c70; signature and types are provisional.
// Calls: [KERNEL::LOCALLOCK, KERNEL::LOCALUNLOCK, FUN_1040_031a, FUN_1058_2560, FUN_1050_0b7a, FUN_1058_29f8]
// Callers: [FUN_1050_07c0]

undefined2 __stdcall16far FUN_1058_1c70(uint param_1,int param_2,uint param_3,undefined2 param_4)

{
  undefined2 uVar1;
  undefined1 *puVar2;
  uint uVar3;
  int iVar4;
  undefined2 uVar5;
  undefined2 uVar6;
  int local_8;
  
  local_8 = 0;
  uVar6 = param_4;
  puVar2 = (undefined1 *)LOCALLOCK();
  if ((param_3 == 0) && ((param_1 & 0x40) == 0)) {
    param_3 = FUN_1058_29f8(param_1,0xe,0x215,0x32f0,param_2);
    param_3 = param_3 & 0xff;
  }
  *puVar2 = 8;
  puVar2[1] = (undefined1)param_3;
  *(uint *)(puVar2 + 8) = *(uint *)(puVar2 + 8) & 0xffbf | 0x80;
  iVar4 = param_3 * 6;
  uVar5 = 0x1058;
  uVar1 = *(undefined2 *)(iVar4 + 0x1d86);
  *(undefined2 *)(puVar2 + 2) = *(undefined2 *)(iVar4 + 0x1d84);
  *(undefined2 *)(puVar2 + 4) = uVar1;
  if (param_3 == 0) {
    puVar2[9] = puVar2[9] | 1;
  }
  else if ((param_1 & 1) == 0) {
    if ((param_1 & 0xc) == 0) {
      uVar5 = 0x1040;
      uVar3 = FUN_1040_031a(100);
      if ((uint)((param_2 + 10) * 2) <= uVar3) goto LAB_1058_1d2f;
    }
    local_8 = FUN_1058_2560(param_1,0xf,param_2,param_4);
    local_8 = local_8 * 5;
  }
LAB_1058_1d2f:
  LOCALUNLOCK(uVar5,param_4,uVar6);
  iVar4 = FUN_1050_0b7a(0,0,0,*(undefined2 *)(iVar4 + 0x1d82),0x38,3,param_4);
  if ((iVar4 == 0) ||
     ((local_8 != 0 && (iVar4 = FUN_1050_0b7a(0,0,0,local_8,3,3,param_4), iVar4 == 0)))) {
    param_4 = 0;
  }
  return param_4;
}


