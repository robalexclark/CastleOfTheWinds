// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10b0:2286; signature and types are provisional.
// Calls: [FUN_10b0_2d60]
// Callers: [FUN_10b0_2190]

void __stdcall16far FUN_10b0_2286(undefined2 param_1,undefined2 param_2,undefined2 *param_3)

{
  char *pcVar1;
  uint uVar2;
  int unaff_BP;
  char *pcVar3;
  undefined2 unaff_SS;
  undefined4 uVar4;
  int local_8;
  char *local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  local_6 = (char *)*param_3;
  uVar2 = 0xffff;
  pcVar3 = local_6;
  do {
    if (uVar2 == 0) break;
    uVar2 = uVar2 - 1;
    pcVar1 = pcVar3;
    pcVar3 = pcVar3 + 1;
  } while (*pcVar1 != '\0');
  local_8 = ~uVar2 - 1;
  uVar4 = FUN_10b0_2d60(1,&local_8,unaff_SS,param_1,param_2);
  FUN_10b0_2d60(local_8,local_6,0x10f8,uVar4);
  return;
}


