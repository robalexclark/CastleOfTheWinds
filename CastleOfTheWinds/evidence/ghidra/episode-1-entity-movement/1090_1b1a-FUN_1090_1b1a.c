// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1090:1b1a; signature and types are provisional.
// Calls: [FUN_10a0_228a, FUN_1090_2c0c]
// Callers: [FUN_1090_14b2, FUN_1090_17c6, FUN_1090_15d4]

undefined2 __stdcall16far FUN_1090_1b1a(int param_1,uint param_2,uint param_3,int param_4)

{
  byte bVar1;
  uint uVar2;
  int iVar3;
  undefined2 uVar4;
  byte *pbVar5;
  
  if (((((DAT_10f8_0480 == param_3) || (param_3 == 0xffff)) || (DAT_10f8_0482 == param_2)) ||
      (param_2 == 0xffff)) || ((DAT_10f8_4d1c == param_3 && (DAT_10f8_4d1d == param_2)))) {
    return 0;
  }
  iVar3 = (param_3 * 0x40 + param_2) * 3;
  pbVar5 = (byte *)(iVar3 + 0xce2);
  uVar2 = (uint)*(byte *)(iVar3 + 0xce4);
  if ((uVar2 != 0) && (*(int *)*(undefined2 *)((undefined2 *)&DAT_10f8_4960)[uVar2] != 0)) {
    return 0;
  }
  bVar1 = *pbVar5;
  uVar2 = (uint)bVar1;
  if (uVar2 == 0x19) {
    uVar4 = 0x40;
LAB_1090_1c28:
    iVar3 = FUN_1090_2c0c(0,uVar4,param_4);
    if (iVar3 != 0) {
      return 1;
    }
  }
  else {
    if (uVar2 < 0x1a) {
      if (uVar2 == 0x10) {
        uVar4 = 6;
        goto LAB_1090_1c28;
      }
      if ((0x10 < uVar2) || ((bVar1 != 0 && (bVar1 != 9)))) goto LAB_1090_1bd2;
    }
    else if ((uVar2 < 0x26) ||
            ((2 < uVar2 - 0x26 && uVar2 != 0x29 &&
             ((uVar2 - 0x29 < 0x18 ||
              ((2 < uVar2 - 0x41 && uVar2 != 0x44 &&
               ((uVar2 - 0x44 < 0x19 || (2 < uVar2 - 0x5d && uVar2 != 0x60))))))))))
    goto LAB_1090_1bd2;
    iVar3 = FUN_1090_2c0c(0,0x20,param_4);
    if (iVar3 != 0) {
      if (*(char *)(((uint)*(byte *)(param_4 + 0x16) * 0x40 + (uint)*(byte *)(param_4 + 0x17)) * 3 +
                   0xce2) == '\0') {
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
LAB_1090_1bd2:
  uVar4 = FUN_10a0_228a(*pbVar5);
  return uVar4;
}


