// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1060:523a; signature and types are provisional.
// Calls: [FUN_1058_1f58, KERNEL::LOCALLOCK, KERNEL::LOCALUNLOCK]
// Callers: [FUN_1028_0f00, FUN_1048_0dee, FUN_1048_00ca]

int __stdcall16far FUN_1060_523a(char *param_1)

{
  char *pcVar1;
  char *pcVar2;
  int iVar3;
  undefined1 *puVar4;
  uint uVar5;
  uint uVar6;
  char *pcVar7;
  
  uVar5 = 0xffff;
  pcVar7 = param_1;
  do {
    if (uVar5 == 0) break;
    uVar5 = uVar5 - 1;
    pcVar1 = pcVar7;
    pcVar7 = pcVar7 + 1;
  } while (*pcVar1 != '\0');
  uVar6 = ~uVar5 - 1;
  iVar3 = FUN_1058_1f58(~uVar5,0x42);
  if (iVar3 != 0) {
    puVar4 = (undefined1 *)LOCALLOCK(0x1058,iVar3);
    pcVar7 = puVar4 + 1;
    for (uVar5 = uVar6 >> 1; uVar5 != 0; uVar5 = uVar5 - 1) {
      pcVar2 = pcVar7;
      pcVar7 = pcVar7 + 2;
      pcVar1 = param_1;
      param_1 = param_1 + 2;
      *(undefined2 *)pcVar2 = *(undefined2 *)pcVar1;
    }
    for (uVar5 = (uint)((uVar6 & 1) != 0); uVar5 != 0; uVar5 = uVar5 - 1) {
      pcVar2 = pcVar7;
      pcVar7 = pcVar7 + 1;
      pcVar1 = param_1;
      param_1 = param_1 + 1;
      *pcVar2 = *pcVar1;
    }
    *puVar4 = (char)uVar6;
    LOCALUNLOCK(0x2cf0,iVar3);
  }
  return iVar3;
}


