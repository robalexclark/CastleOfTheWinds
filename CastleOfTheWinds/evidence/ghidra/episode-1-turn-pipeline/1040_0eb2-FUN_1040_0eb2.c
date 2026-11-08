// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1040:0eb2; signature and types are provisional.
// Calls: [FUN_1058_0066, FUN_1058_01c2, USER::MESSAGEBEEP]
// Callers: [FUN_1038_04a4]

void __stdcall16far FUN_1040_0eb2(undefined2 param_1)

{
  int iVar1;
  int unaff_BP;
  uint local_8;
  uint local_6 [3];
  
  local_6[2] = unaff_BP + 1;
  local_6[1] = 0x10f8;
  iVar1 = FUN_1058_0066(&local_8,local_6);
  if (iVar1 == 0) {
    MESSAGEBEEP(0x1058,0);
    return;
  }
  switch(param_1) {
  case 0xd:
    local_6[0] = local_6[0] - 1;
    break;
  case 0xe:
    local_6[0] = local_6[0] - 1;
    goto LAB_1040_0f23;
  case 0xf:
    goto LAB_1040_0f23;
  case 0x10:
    local_6[0] = local_6[0] + 1;
LAB_1040_0f23:
    local_8 = local_8 + 1;
    break;
  case 0x11:
    local_6[0] = local_6[0] + 1;
    break;
  case 0x12:
    local_6[0] = local_6[0] + 1;
    goto LAB_1040_0f3d;
  case 0x13:
    goto LAB_1040_0f3d;
  case 0x14:
    local_6[0] = local_6[0] - 1;
LAB_1040_0f3d:
    local_8 = local_8 - 1;
    break;
  default:
    goto switchD_1040_0ee8_caseD_15;
  case 0x1b:
    local_6[0] = (uint)DAT_10f8_4d1c;
    local_8 = (uint)DAT_10f8_4d1d;
  }
  FUN_1058_01c2(local_8,local_6[0]);
switchD_1040_0ee8_caseD_15:
  if ((DAT_10f8_032a == 0xb) || (DAT_10f8_032a == 0x16)) {
    DAT_10f8_032c = DAT_10f8_032a;
  }
  return;
}


