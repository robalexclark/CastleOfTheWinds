// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1020:0000; signature and types are provisional.
// Calls: []
// Callers: [INVENTORYWNDPROC, DUNGEONWNDPROC, WNDPROC]

uint __stdcall16far FUN_1020_0000(uint param_1)

{
  byte bVar1;
  char cVar2;
  
                    /* Segment:    5
                       Offset:     000149a0
                       Length:     1358
                       Min Alloc:  1358
                       Flags:      1d10
                           Code
                           Discardable
                           Moveable
                           LoadOnCall
                           Impure (Non-shareable)
                        */
  if (DAT_10d8_0238 == 0) {
    switch(param_1) {
    case 0x20:
    case 0x2e:
      return 0x28;
    default:
      return 0;
    case 0x28:
      DAT_10d8_038e = 1;
      return 9;
    case 0x29:
      DAT_10d8_038e = 1;
      return 10;
    case 0x3c:
      return 9;
    case 0x3e:
      return 10;
    case 0x42:
      DAT_10d8_023e = 1;
      DAT_10d8_0240 = 1;
      return 0x30;
    case 0x43:
    case 99:
      return 0x17;
    case 0x44:
    case 100:
      return 0x36;
    case 0x46:
    case 0x66:
      return 0x3a;
    case 0x47:
    case 0x67:
      return 0x1c;
    case 0x48:
      DAT_10d8_023e = 1;
      DAT_10d8_0240 = 1;
      return 0x31;
    case 0x49:
    case 0x69:
      return 0x33;
    case 0x4a:
      DAT_10d8_023e = 1;
      DAT_10d8_0240 = 1;
      return 0x2f;
    case 0x4b:
      DAT_10d8_023e = 1;
      DAT_10d8_0240 = 1;
      return 0x2b;
    case 0x4c:
      DAT_10d8_023e = 1;
      DAT_10d8_0240 = 1;
      return 0x2d;
    case 0x4d:
    case 0x5a:
    case 0x6d:
    case 0x7a:
      return 0x37;
    case 0x4e:
      DAT_10d8_023e = 1;
      DAT_10d8_0240 = 1;
      return 0x2e;
    case 0x4f:
    case 0x6f:
      return 0xc;
    case 0x52:
      return 0x50;
    case 0x53:
    case 0x73:
      return 0x2a;
    case 0x55:
      DAT_10d8_023e = 1;
      DAT_10d8_0240 = 1;
      return 0x2c;
    case 0x56:
    case 0x76:
      return 0x1d;
    case 0x58:
    case 0x78:
      return 0x19;
    case 0x59:
      DAT_10d8_023e = 1;
      DAT_10d8_0240 = 1;
      return 0x32;
    case 0x62:
      return 6;
    case 0x68:
      return 7;
    case 0x6a:
      return 5;
    case 0x6b:
      return 1;
    case 0x6c:
      return 3;
    case 0x6e:
      return 4;
    case 0x72:
      return 0x3b;
    case 0x75:
      return 2;
    case 0x79:
      return 8;
    }
  }
  bVar1 = (byte)param_1;
  if (DAT_10d8_0238 != 0x35) {
    if (0x35 < DAT_10d8_0238) {
      return DAT_10d8_0238;
    }
    cVar2 = (char)DAT_10d8_0238;
    if (cVar2 != '\x1a') {
      if (cVar2 < '\x1b') {
        if (cVar2 == '\v') goto LAB_1020_022a;
        cVar2 = cVar2 + -0x16;
      }
      else {
        if (cVar2 == '\'') {
          if (param_1 == 0x79) {
            return 0x25;
          }
          if (0x79 < param_1) {
            return 0;
          }
          if (bVar1 == 0x68) {
            return 0x24;
          }
          if (0x68 < bVar1) {
            if (bVar1 == 0x6a) {
              return 0x22;
            }
            if (bVar1 == 0x6b) {
              return 0x1e;
            }
            if (bVar1 == 0x6c) {
              return 0x20;
            }
            if (bVar1 != 0x6e) {
              if (bVar1 != 0x75) {
                return 0;
              }
              return 0x1f;
            }
            return 0x21;
          }
          if (bVar1 == 0xd) {
            return DAT_10d8_0238;
          }
          if (bVar1 == 0x1b) {
            return 0x15;
          }
          if (bVar1 == 0x2e) {
            return 0x26;
          }
          if (bVar1 != 0x62) {
            return 0;
          }
          return 0x23;
        }
        cVar2 = cVar2 + -0x29;
      }
      if (cVar2 != '\0') {
        return CONCAT11((char)(DAT_10d8_0238 >> 8),cVar2);
      }
    }
  }
LAB_1020_022a:
  if (param_1 == 0x79) {
    return 0x14;
  }
  if (param_1 < 0x7a) {
    if (bVar1 == 0x68) {
      return 0x13;
    }
    if (bVar1 < 0x69) {
      if (bVar1 == 0xd) {
        return DAT_10d8_0238;
      }
      if (bVar1 == 0x1b) {
        return 0x15;
      }
      if (bVar1 == 0x2e) {
        return 0x1b;
      }
      if (bVar1 == 0x62) {
        return 0x12;
      }
    }
    else {
      if (bVar1 == 0x6a) {
        return 0x11;
      }
      if (bVar1 == 0x6b) {
        return 0xd;
      }
      if (bVar1 == 0x6c) {
        return 0xf;
      }
      if (bVar1 == 0x6e) {
        return 0x10;
      }
      if (bVar1 == 0x75) {
        return 0xe;
      }
    }
  }
  return 0;
}


