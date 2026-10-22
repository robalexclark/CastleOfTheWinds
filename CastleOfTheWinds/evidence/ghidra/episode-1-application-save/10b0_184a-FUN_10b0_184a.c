// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10b0:184a; signature and types are provisional.
// Calls: [FUN_1010_02ea]
// Callers: [FUN_10b0_1724, FUN_10b0_01fe, FUN_10b0_17da]

uint __stdcall16far FUN_10b0_184a(undefined2 param_1,undefined2 *param_2)

{
  char *pcVar1;
  char *pcVar2;
  uint uVar3;
  uint uVar4;
  int iVar5;
  int unaff_BP;
  char *pcVar6;
  byte local_5 [3];
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  local_5[1] = 0xf8;
  local_5[2] = 0x10;
  pcVar2 = (char *)*param_2;
  iVar5 = -1;
  pcVar6 = pcVar2;
  do {
    if (iVar5 == 0) break;
    iVar5 = iVar5 + -1;
    pcVar1 = pcVar6;
    pcVar6 = pcVar6 + 1;
  } while (*pcVar1 != '\0');
  local_5[0] = ~(byte)iVar5 - 1;
  iVar5 = FUN_1010_02ea(local_5,1,1,param_1);
  if ((iVar5 == 1) &&
     (uVar3 = (uint)local_5[0], uVar4 = FUN_1010_02ea(pcVar2,1,uVar3,param_1), uVar4 == uVar3)) {
    return uVar4;
  }
  return 0;
}


