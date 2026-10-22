// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1000:2320; signature and types are provisional.
// Calls: [USER::SETFOCUS]
// Callers: [WNDPROC]

void __cdecl16far FUN_1000_2320(void)

{
  undefined2 uVar1;
  
  if (DAT_10d8_0098 != 3) {
    switch(DAT_10d8_4fce) {
    case 0:
    case 1:
    case 4:
    case 5:
    case 6:
    case 7:
      uVar1 = DAT_10d8_4fc6;
      break;
    case 2:
      uVar1 = DAT_10d8_4e8e;
      if (DAT_10d8_4a1a != -1) {
        uVar1 = *(undefined2 *)((int)(undefined2 *)&DAT_10d8_4c66 + DAT_10d8_4a1a * 0x11);
      }
      break;
    case 3:
      uVar1 = DAT_10d8_3d8a;
      break;
    default:
      goto switchD_1000_2341_default;
    }
    SETFOCUS(0x1000,uVar1);
  }
switchD_1000_2341_default:
  return;
}


