// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1078:3cda; signature and types are provisional.
// Calls: [FUN_1088_230a, FUN_1078_50d6]
// Callers: [FUN_1078_3794, FUN_1078_3986, FUN_1078_3672]

undefined2 __stdcall16far FUN_1078_3cda(int param_1,uint param_2,uint param_3,int param_4)

{
  byte bVar1;
  uint uVar2;
  int iVar3;
  undefined2 uVar4;
  byte *pbVar5;
  
  if (((((DAT_10d8_0388 == param_3) || (param_3 == 0xffff)) || (DAT_10d8_038a == param_2)) ||
      (param_2 == 0xffff)) || ((DAT_10d8_4e22 == param_3 && (DAT_10d8_4e23 == param_2)))) {
    return 0;
  }
  iVar3 = (param_3 * 0x40 + param_2) * 3;
  pbVar5 = (byte *)(iVar3 + 0xcf2);
  uVar2 = (uint)*(byte *)(iVar3 + 0xcf4);
  if ((uVar2 != 0) && (*(int *)*(undefined2 *)((undefined2 *)&DAT_10d8_4a66)[uVar2] != 0)) {
    return 0;
  }
  bVar1 = *pbVar5;
  uVar2 = (uint)bVar1;
  if (uVar2 == 0x19) {
    uVar4 = 0x40;
LAB_1078_3de8:
    iVar3 = FUN_1078_50d6(0,uVar4,param_4);
    if (iVar3 != 0) {
      return 1;
    }
  }
  else {
    if (uVar2 < 0x1a) {
      if (uVar2 == 0x10) {
        uVar4 = 6;
        goto LAB_1078_3de8;
      }
      if ((0x10 < uVar2) || ((bVar1 != 0 && (bVar1 != 9)))) goto LAB_1078_3d92;
    }
    else if ((uVar2 < 0x26) ||
            ((2 < uVar2 - 0x26 && uVar2 != 0x29 &&
             ((uVar2 - 0x29 < 0x18 ||
              ((2 < uVar2 - 0x41 && uVar2 != 0x44 &&
               ((uVar2 - 0x44 < 0x19 || (2 < uVar2 - 0x5d && uVar2 != 0x60))))))))))
    goto LAB_1078_3d92;
    iVar3 = FUN_1078_50d6(0,0x20,param_4);
    if (iVar3 != 0) {
      if (*(char *)(((uint)*(byte *)(param_4 + 0x16) * 0x40 + (uint)*(byte *)(param_4 + 0x17)) * 3 +
                   0xcf2) == '\0') {
        return 1;
      }
      if (param_1 == 0) {
        return 1;
      }
      if (param_1 == 1) {
        return 1;
      }
    }
  }
LAB_1078_3d92:
  uVar4 = FUN_1088_230a(*pbVar5);
  return uVar4;
}


