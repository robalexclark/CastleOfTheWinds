// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1098:12a6; signature and types are provisional.
// Calls: [KERNEL::LOCALLOCK, FUN_1058_0314, FUN_10a0_1326, FUN_1098_0e20, FUN_1098_1228, KERNEL::LOCALUNLOCK, FUN_1090_18fe]
// Callers: [FUN_1098_133a, FUN_1050_224c, FUN_1098_1190, FUN_10d8_0000, FUN_10f0_0000, FUN_1088_0b70, FUN_10a8_34fa]

int __stdcall16far
FUN_1098_12a6(byte param_1,undefined2 param_2,undefined2 param_3,undefined2 param_4,
             undefined2 param_5)

{
  int iVar1;
  char *pcVar2;
  int iVar3;
  int iVar4;
  
  iVar1 = FUN_1098_0e20(param_2,param_3,*(undefined2 *)(DAT_10f8_0096 * 0x24 + 0x3d88));
  if (iVar1 != 0) {
    iVar4 = iVar1;
    pcVar2 = (char *)LOCALLOCK();
    if (((param_1 & 1) == 0) &&
       (((param_1 & 2) != 0 || ((*pcVar2 != '\x05' && (iVar3 = FUN_1058_0314(2), iVar3 == 0)))))) {
      pcVar2[10] = pcVar2[10] & 0xfe;
    }
    else {
      pcVar2[10] = pcVar2[10] | 1;
    }
    pcVar2[0x16] = -1;
    FUN_1090_18fe(param_4,param_5,pcVar2);
    LOCALUNLOCK(0x1090,iVar1,iVar4);
    FUN_1098_1228(iVar1);
    FUN_10a0_1326(1,param_4,param_5);
    return iVar1;
  }
  return 0;
}


