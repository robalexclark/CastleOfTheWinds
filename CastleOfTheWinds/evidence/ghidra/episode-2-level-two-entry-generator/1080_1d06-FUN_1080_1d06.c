// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1080:1d06; signature and types are provisional.
// Calls: [FUN_1080_1880, FUN_1088_135c, FUN_1040_031a, FUN_1080_1c88, FUN_1078_3abe, KERNEL::LOCALLOCK, KERNEL::LOCALUNLOCK]
// Callers: [FUN_1070_0c64, FUN_1090_34b8, FUN_1038_24ce, FUN_1080_1d9a, FUN_1080_1bf0, FUN_10b8_0000]

int __stdcall16far
FUN_1080_1d06(byte param_1,undefined2 param_2,undefined2 param_3,undefined2 param_4,
             undefined2 param_5)

{
  int iVar1;
  char *pcVar2;
  int iVar3;
  int iVar4;
  
  iVar1 = FUN_1080_1880(param_2,param_3,*(undefined2 *)(DAT_10d8_0096 * 0x24 + 0x3d98));
  if (iVar1 != 0) {
    iVar4 = iVar1;
    pcVar2 = (char *)LOCALLOCK();
    if (((param_1 & 1) == 0) &&
       (((param_1 & 2) != 0 || ((*pcVar2 != '\x05' && (iVar3 = FUN_1040_031a(2), iVar3 == 0)))))) {
      pcVar2[10] = pcVar2[10] & 0xfe;
    }
    else {
      pcVar2[10] = pcVar2[10] | 1;
    }
    pcVar2[0x16] = -1;
    FUN_1078_3abe(param_4,param_5,pcVar2);
    LOCALUNLOCK(0x1078,iVar1,iVar4);
    FUN_1080_1c88(iVar1);
    FUN_1088_135c(1,param_4,param_5);
    return iVar1;
  }
  return 0;
}


