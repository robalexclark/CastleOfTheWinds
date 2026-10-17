// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1000:2348; signature and types are provisional.
// Calls: [USER::SETFOCUS]
// Callers: [WNDPROC]

void __cdecl16far FUN_1000_2348(void)

{
  undefined2 uVar1;
  
  if (DAT_10f8_0098 != 3) {
    switch(DAT_10f8_4eb6) {
    case 0:
    case 1:
    case 4:
    case 5:
    case 6:
    case 7:
      uVar1 = DAT_10f8_4eae;
      break;
    case 2:
      uVar1 = DAT_10f8_4d88;
      if (DAT_10f8_4914 != -1) {
        uVar1 = *(undefined2 *)((undefined1 *)&DAT_10f8_4b60 + DAT_10f8_4914 * 0x11);
      }
      break;
    case 3:
      uVar1 = DAT_10f8_3d7a;
      break;
    default:
      goto switchD_1000_2369_default;
    }
    SETFOCUS(0x1000,uVar1);
  }
switchD_1000_2369_default:
  return;
}


