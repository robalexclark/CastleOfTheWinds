// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1058:23bc; signature and types are provisional.
// Calls: [KERNEL::LOCALLOCK, FUN_1050_0b7a, FUN_1058_29f8, KERNEL::LOCALUNLOCK, FUN_1040_031a, FUN_1058_2658]
// Callers: [FUN_1050_07c0]

undefined2 __stdcall16far FUN_1058_23bc(uint param_1,int param_2,uint param_3,undefined2 param_4)

{
  undefined2 uVar1;
  undefined1 *puVar2;
  int iVar3;
  uint uVar4;
  undefined2 uVar5;
  
  uVar5 = param_4;
  puVar2 = (undefined1 *)LOCALLOCK();
  if ((param_3 == 0) && ((param_1 & 0x40) == 0)) {
    param_3 = FUN_1058_29f8(param_1,0x12,0x1ef,0x32f0,param_2);
    param_3 = param_3 & 0xff;
  }
  *puVar2 = 6;
  puVar2[1] = (undefined1)param_3;
  *(uint *)(puVar2 + 8) = *(uint *)(puVar2 + 8) & 0xffbf | 0x80;
  iVar3 = param_3 * 10;
  uVar1 = *(undefined2 *)(iVar3 + 0x24b0);
  *(undefined2 *)(puVar2 + 2) = *(undefined2 *)(iVar3 + 0x24ae);
  *(undefined2 *)(puVar2 + 4) = uVar1;
  if (param_3 == 0) {
    puVar2[9] = puVar2[9] | 1;
  }
  LOCALUNLOCK(0x1058,param_4,uVar5);
  iVar3 = FUN_1050_0b7a(0,*(undefined2 *)(iVar3 + 0x24b2),*(undefined2 *)(iVar3 + 0x24b4),
                        *(undefined2 *)(iVar3 + 0x24ac),0xd,3,param_4);
  uVar5 = 0;
  if ((((iVar3 != 0) && (uVar5 = param_4, param_3 != 0)) && ((param_1 & 1) == 0)) &&
     (((param_1 & 0xc) != 0 ||
      ((param_2 != 0 && (uVar4 = FUN_1040_031a(100), uVar4 < (uint)((param_2 + 10) * 2))))))) {
    iVar3 = FUN_1040_031a(param_2);
    FUN_1058_2658(param_1,iVar3 + 1,param_4);
  }
  return uVar5;
}


