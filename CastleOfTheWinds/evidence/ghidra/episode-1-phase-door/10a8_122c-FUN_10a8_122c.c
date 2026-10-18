// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10a8:122c; signature and types are provisional.
// Calls: [FUN_1058_0a4a, FUN_1058_0724, FUN_1058_1178, USER::SETRECT]
// Callers: [FUN_10a8_11bc, FUN_1090_27de]

void __stdcall16far FUN_10a8_122c(undefined2 *param_1,undefined2 *param_2,int param_3,int param_4)

{
  int iVar1;
  int iVar2;
  uint uVar3;
  int unaff_BP;
  undefined2 unaff_CS;
  undefined1 local_16 [8];
  undefined2 local_e;
  undefined2 local_c;
  undefined2 local_a;
  undefined2 local_8;
  int local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  local_6 = 0;
  iVar1 = param_3 + -10;
  if (iVar1 < 0) {
    iVar1 = 0;
  }
  iVar2 = param_4 + -10;
  if (iVar2 < 0) {
    iVar2 = 0;
  }
  SETRECT(unaff_CS,((param_4 + 10U) - DAT_10f8_0480 & -(uint)(param_4 + 10U < DAT_10f8_0480)) +
                   DAT_10f8_0480,
          ((param_3 + 10U) - DAT_10f8_0482 & -(uint)(param_3 + 10U < DAT_10f8_0482)) + DAT_10f8_0482
          ,iVar2,iVar1,local_16);
  iVar1 = local_6;
  while (iVar1 = iVar1 + 1, iVar1 < 10) {
    iVar2 = FUN_1058_0a4a(0xd,&local_e,&local_c,local_16);
    if (iVar2 == 0) {
      FUN_1058_0724(0xd,&local_e,&local_c);
    }
    uVar3 = FUN_1058_1178(local_e,local_c,param_3,param_4);
    if (4 < uVar3) break;
    local_a = local_c;
    local_8 = local_e;
  }
  if (iVar1 == 10) {
    local_c = local_a;
    local_e = local_8;
  }
  *param_2 = local_c;
  *param_1 = local_e;
  return;
}


