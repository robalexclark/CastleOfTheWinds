// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1068:0cac; signature and types are provisional.
// Calls: [FUN_1068_1956, USER::LOADICON]
// Callers: [INVENTORYWNDPROC, OBJLISTWNDPROC, FUN_10a0_08c4]

void __stdcall16far FUN_1068_0cac(undefined1 *param_1)

{
  int iVar1;
  byte bVar2;
  undefined2 unaff_CS;
  undefined2 uVar3;
  uint local_6;
  
  if (param_1 == (undefined1 *)0x0) {
    local_6 = 0x5f;
    uVar3 = unaff_CS;
    goto LAB_1068_1175;
  }
  uVar3 = 0x1068;
  switch(*param_1) {
  case 1:
    if (((param_1[9] & 1) == 0) && (iVar1 = FUN_1068_1956(0,param_1), iVar1 == 0)) {
switchD_1068_0d2d_caseD_1:
      uVar3 = 0x1068;
      local_6 = 0x46;
    }
    else {
      uVar3 = 0x1068;
      switch(param_1[1]) {
      case 0:
        local_6 = 0x90;
        break;
      default:
        goto switchD_1068_0d2d_caseD_1;
      case 2:
        local_6 = 0x8b;
        break;
      case 4:
      case 5:
      case 8:
        local_6 = 0xa1;
        break;
      case 10:
        local_6 = 0x8c;
        break;
      case 0x10:
        local_6 = 0x8d;
        break;
      case 0x22:
      case 0x23:
      case 0x24:
      case 0x25:
        local_6 = 0x8f;
        break;
      case 0x26:
      case 0x27:
      case 0x28:
      case 0x29:
      case 0x2a:
        local_6 = 0x8e;
      }
    }
    break;
  case 2:
    if (param_1[1] == '\x01') {
      local_6 = 0x48;
    }
    else {
      local_6 = 0x47;
    }
    break;
  case 3:
    if (((param_1[9] & 1) == 0) && (iVar1 = FUN_1068_1956(0,param_1), iVar1 == 0)) {
      local_6 = 0x49;
      break;
    }
    bVar2 = *(byte *)((byte)param_1[1] + 0x119e);
    goto LAB_1068_0de6;
  case 4:
    if (((param_1[9] & 1) == 0) && (iVar1 = FUN_1068_1956(0,param_1), iVar1 == 0)) {
      local_6 = 0x4a;
      break;
    }
    bVar2 = *(byte *)((byte)param_1[1] + 0x118d);
    goto LAB_1068_0de6;
  case 5:
    if ((param_1[9] & 1) == 0) {
      local_6 = 0x4b;
      break;
    }
    bVar2 = *(byte *)((byte)param_1[1] + 0x11ee);
    goto LAB_1068_0de6;
  case 6:
    if ((((param_1[9] & 1) == 0) || (bVar2 = param_1[9] & 6, (param_1[9] & 6) == 0)) || (bVar2 == 6)
       ) {
      bVar2 = *(byte *)((byte)param_1[1] + 0x11dc);
    }
    else if (bVar2 == 2) {
      bVar2 = *(byte *)((byte)param_1[1] + 0x11b8);
    }
    else {
      if (bVar2 != 4) break;
      bVar2 = *(byte *)((byte)param_1[1] + 0x11ca);
    }
    goto LAB_1068_0de6;
  case 7:
    if ((((param_1[9] & 1) == 0) || (bVar2 = param_1[9] & 6, (param_1[9] & 6) == 0)) || (bVar2 == 6)
       ) {
      if (param_1[1] == '\0') {
        local_6 = 0x6e;
      }
      else if ((byte)param_1[1] < 4) {
        local_6 = 0x50;
      }
      else {
        local_6 = 0x4f;
      }
    }
    else if (bVar2 == 2) {
      if ((byte)param_1[1] < 4) {
        local_6 = 0x85;
      }
      else {
        local_6 = 0x6c;
      }
    }
    else if (bVar2 == 4) {
      if ((byte)param_1[1] < 4) {
        local_6 = 0x86;
      }
      else {
        local_6 = 0x6d;
      }
    }
    break;
  case 8:
    if ((((param_1[9] & 1) == 0) || (bVar2 = param_1[9] & 6, (param_1[9] & 6) == 0)) || (bVar2 == 6)
       ) {
      if (param_1[1] == '\0') {
        local_6 = 0xa2;
      }
      else if (((byte)param_1[1] < 3) || (param_1[1] == '\x04')) {
        local_6 = 0x52;
      }
      else {
        local_6 = 0x51;
      }
    }
    else if (bVar2 == 2) {
      if (((byte)param_1[1] < 3) || (param_1[1] == '\x04')) {
        local_6 = 0x87;
      }
      else {
        local_6 = 0x93;
      }
    }
    else if (bVar2 == 4) {
      if (((byte)param_1[1] < 3) || (param_1[1] == '\x04')) {
        local_6 = 0x88;
      }
      else {
        local_6 = 0x94;
      }
    }
    break;
  case 9:
    if ((((param_1[9] & 1) == 0) || (bVar2 = param_1[9] & 6, (param_1[9] & 6) == 0)) || (bVar2 == 6)
       ) {
      if (param_1[1] == '\0') {
        local_6 = 0xa3;
      }
      else if (param_1[1] == '\x01') {
        local_6 = 0x54;
      }
      else {
        local_6 = 0x53;
      }
    }
    else if (bVar2 == 2) {
      if (param_1[1] == '\x01') {
        local_6 = 0x84;
      }
      else {
        local_6 = 0x81;
      }
    }
    else if (bVar2 == 4) {
      if (param_1[1] == '\x01') {
        local_6 = 0x83;
      }
      else {
        local_6 = 0x80;
      }
    }
    break;
  case 10:
    if (param_1[1] == '\0') {
      local_6 = 0xae;
    }
    else if ((((param_1[9] & 1) == 0) || (bVar2 = param_1[9] & 6, (param_1[9] & 6) == 0)) ||
            (bVar2 == 6)) {
      local_6 = 0x55;
    }
    else if (bVar2 == 2) {
      local_6 = 0x7a;
    }
    else if (bVar2 == 4) {
      local_6 = 0x79;
    }
    break;
  case 0xb:
    if (param_1[1] == '\0') {
      local_6 = 0xad;
    }
    else if ((((param_1[9] & 1) == 0) || (bVar2 = param_1[9] & 6, (param_1[9] & 6) == 0)) ||
            (bVar2 == 6)) {
      local_6 = 0x56;
    }
    else if (bVar2 == 2) {
      if (param_1[1] == '\x05') {
        local_6 = 0x7f;
      }
      else {
        local_6 = 0x7e;
      }
    }
    else if (bVar2 == 4) {
      local_6 = 0x7d;
    }
    break;
  case 0xc:
    if (param_1[1] == '\0') {
      local_6 = 0xaf;
    }
    else if ((((param_1[9] & 1) == 0) || (bVar2 = param_1[9] & 6, (param_1[9] & 6) == 0)) ||
            (bVar2 == 6)) {
      local_6 = 0x57;
    }
    else if (bVar2 == 2) {
      local_6 = 0x7c;
    }
    else if (bVar2 == 4) {
      local_6 = 0x7b;
    }
    break;
  case 0xd:
    if ((((param_1[9] & 1) == 0) || (bVar2 = param_1[9] & 6, (param_1[9] & 6) == 0)) || (bVar2 == 6)
       ) {
      local_6 = 0x58;
    }
    else if (bVar2 == 2) {
      local_6 = 0x91;
    }
    else if (bVar2 == 4) {
      local_6 = 0x92;
    }
    break;
  case 0xe:
    if (param_1[1] == '\0') {
      local_6 = 0xb2;
    }
    else if ((((param_1[9] & 1) == 0) || (bVar2 = param_1[9] & 6, (param_1[9] & 6) == 0)) ||
            (bVar2 == 6)) {
      local_6 = 0x59;
    }
    else if (bVar2 == 2) {
      if (param_1[1] == '\x06') {
        local_6 = 0x76;
      }
      else {
        local_6 = 0x77;
      }
    }
    else if (bVar2 == 4) {
      local_6 = 0x78;
    }
    break;
  case 0xf:
    bVar2 = *(byte *)((byte)param_1[1] + 0x11b2);
    goto LAB_1068_0de6;
  case 0x10:
    bVar2 = *(byte *)((byte)param_1[1] + 0x11f9);
    goto LAB_1068_0de6;
  case 0x11:
    local_6 = 0x5e;
    break;
  case 0x12:
    bVar2 = *(byte *)((byte)param_1[1] + 0x1194);
LAB_1068_0de6:
    uVar3 = 0x1068;
    local_6 = (uint)bVar2;
    break;
  case 0x13:
    local_6 = 0x28;
    uVar3 = 0x1068;
    break;
  case 0x14:
    local_6 = 0xc2;
    uVar3 = 0x1068;
    break;
  default:
    local_6 = 1;
    uVar3 = unaff_CS;
  }
LAB_1068_1175:
  LOADICON(uVar3,local_6,0);
  return;
}


