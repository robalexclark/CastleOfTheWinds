// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1020:0328; signature and types are provisional.
// Calls: [USER::GETKEYSTATE]
// Callers: [DUNGEONWNDPROC]

int __stdcall16far FUN_1020_0328(uint param_1)

{
  byte bVar1;
  char cVar2;
  int iVar3;
  
  iVar3 = GETKEYSTATE();
  if (iVar3 < 0) {
    iVar3 = 0x2a;
  }
  else {
    iVar3 = 0;
  }
  if (DAT_10d8_0238 != 0) {
    if (DAT_10d8_0238 != 0x35) {
      if (0x35 < DAT_10d8_0238) {
        return 0;
      }
      cVar2 = (char)DAT_10d8_0238;
      if (cVar2 != '\x1a') {
        if (cVar2 < '\x1b') {
          if ((cVar2 != '\v') && (cVar2 != '\x16')) {
            return 0;
          }
        }
        else {
          if (cVar2 == '\'') {
            switch(param_1) {
            case 0x21:
              return 0x1f;
            case 0x22:
              return 0x21;
            case 0x23:
              return 0x23;
            case 0x24:
              return 0x25;
            case 0x25:
              return 0x24;
            case 0x26:
              return 0x1e;
            case 0x27:
              return 0x20;
            case 0x28:
              return 0x22;
            default:
              return 0;
            }
          }
          if (cVar2 != ')') {
            return 0;
          }
        }
      }
    }
    switch(param_1) {
    case 0x21:
      return 0xe;
    case 0x22:
      return 0x10;
    case 0x23:
      return 0x12;
    case 0x24:
      return 0x14;
    case 0x25:
      return 0x13;
    case 0x26:
      return 0xd;
    case 0x27:
      return 0xf;
    case 0x28:
      return 0x11;
    default:
      return 0;
    }
  }
  DAT_10d8_023e = (uint)(iVar3 != 0);
  if (param_1 == 0x28) {
    DAT_10d8_0240 = DAT_10d8_023e;
    return iVar3 + 5;
  }
  if (0x28 < param_1) {
    DAT_10d8_0240 = DAT_10d8_023e;
    return 0;
  }
  bVar1 = (byte)param_1;
  if (bVar1 == 0x23) {
    DAT_10d8_0240 = DAT_10d8_023e;
    return iVar3 + 6;
  }
  if (bVar1 < 0x24) {
    if (bVar1 == 0xc) {
      DAT_10d8_0240 = DAT_10d8_023e;
      return 0x28;
    }
    if (bVar1 != 0x21) {
      if (bVar1 != 0x22) {
        DAT_10d8_0240 = DAT_10d8_023e;
        return 0;
      }
      DAT_10d8_0240 = DAT_10d8_023e;
      return iVar3 + 4;
    }
    DAT_10d8_0240 = DAT_10d8_023e;
    return iVar3 + 2;
  }
  if (bVar1 == 0x24) {
    DAT_10d8_0240 = DAT_10d8_023e;
    return iVar3 + 8;
  }
  if (bVar1 == 0x25) {
    DAT_10d8_0240 = DAT_10d8_023e;
    return iVar3 + 7;
  }
  if (bVar1 == 0x26) {
    DAT_10d8_0240 = DAT_10d8_023e;
    return iVar3 + 1;
  }
  if (bVar1 != 0x27) {
    DAT_10d8_0240 = DAT_10d8_023e;
    return 0;
  }
  DAT_10d8_0240 = DAT_10d8_023e;
  return iVar3 + 3;
}


