// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1090:122c; signature and types are provisional.
// Calls: [USER::SETRECT, FUN_1040_0a50, FUN_1040_072a, FUN_1040_1176]
// Callers: [FUN_1078_499e, FUN_1090_11bc]

void __stdcall16far FUN_1090_122c(undefined2 *param_1,undefined2 *param_2,int param_3,int param_4)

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
  uStack_4 = 0x10d8;
  local_6 = 0;
  iVar1 = param_3 + -10;
  if (iVar1 < 0) {
    iVar1 = 0;
  }
  iVar2 = param_4 + -10;
  if (iVar2 < 0) {
    iVar2 = 0;
  }
  SETRECT(unaff_CS,((param_4 + 10U) - DAT_10d8_0388 & -(uint)(param_4 + 10U < DAT_10d8_0388)) +
                   DAT_10d8_0388,
          ((param_3 + 10U) - DAT_10d8_038a & -(uint)(param_3 + 10U < DAT_10d8_038a)) + DAT_10d8_038a
          ,iVar2,iVar1,local_16);
  iVar1 = local_6;
  while (iVar1 = iVar1 + 1, iVar1 < 10) {
    iVar2 = FUN_1040_0a50(0xd,&local_e,&local_c,local_16);
    if (iVar2 == 0) {
      FUN_1040_072a(0xd,&local_e,&local_c);
    }
    uVar3 = FUN_1040_1176(local_e,local_c,param_3,param_4);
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


