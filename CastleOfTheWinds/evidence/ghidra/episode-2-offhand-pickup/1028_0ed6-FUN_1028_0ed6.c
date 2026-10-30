// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1028:0ed6; signature and types are provisional.
// Calls: [USER::MESSAGEBEEP, FUN_1040_01c0, FUN_1040_0066]
// Callers: [FUN_1020_04a4]

void __stdcall16far FUN_1028_0ed6(undefined2 param_1)

{
  int iVar1;
  int unaff_BP;
  uint local_8;
  uint local_6 [3];
  
  local_6[2] = unaff_BP + 1;
  local_6[1] = 0x10d8;
  iVar1 = FUN_1040_0066(&local_8,local_6);
  if (iVar1 == 0) {
    MESSAGEBEEP(0x1040,0);
    return;
  }
  switch(param_1) {
  case 0xd:
    local_6[0] = local_6[0] - 1;
    break;
  case 0xe:
    local_6[0] = local_6[0] - 1;
    goto LAB_1028_0f47;
  case 0xf:
    goto LAB_1028_0f47;
  case 0x10:
    local_6[0] = local_6[0] + 1;
LAB_1028_0f47:
    local_8 = local_8 + 1;
    break;
  case 0x11:
    local_6[0] = local_6[0] + 1;
    break;
  case 0x12:
    local_6[0] = local_6[0] + 1;
    goto LAB_1028_0f61;
  case 0x13:
    goto LAB_1028_0f61;
  case 0x14:
    local_6[0] = local_6[0] - 1;
LAB_1028_0f61:
    local_8 = local_8 - 1;
    break;
  default:
    goto switchD_1028_0f0c_caseD_15;
  case 0x1b:
    local_6[0] = (uint)DAT_10d8_4e22;
    local_8 = (uint)DAT_10d8_4e23;
  }
  FUN_1040_01c0(local_8,local_6[0]);
switchD_1028_0f0c_caseD_15:
  if ((DAT_10d8_0238 == 0xb) || (DAT_10d8_0238 == 0x16)) {
    DAT_10d8_023a = DAT_10d8_0238;
  }
  return;
}


