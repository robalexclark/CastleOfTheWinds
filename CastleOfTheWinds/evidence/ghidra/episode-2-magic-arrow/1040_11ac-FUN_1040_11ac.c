// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1040:11ac; signature and types are provisional.
// Calls: []
// Callers: [FUN_1028_0000, FUN_1090_364a, FUN_1038_175a, FUN_1040_0630, FUN_1078_3672, FUN_1040_1db8, FUN_1040_087a, FUN_1090_0808]

void __stdcall16far FUN_1040_11ac(uint param_1,int param_2,int param_3,int *param_4,int *param_5)

{
  char cVar1;
  undefined1 uVar2;
  
  if (param_1 == 0x32) {
switchD_1040_11dc_caseD_7:
    param_3 = param_3 + -1;
LAB_1040_124e:
    *param_5 = param_3;
    param_2 = param_2 + -1;
  }
  else {
    if (0x32 < param_1) {
      return;
    }
    cVar1 = (char)param_1;
    if (cVar1 == '+') {
switchD_1040_11dc_caseD_0:
      param_3 = param_3 + -1;
LAB_1040_1234:
      *param_5 = param_3;
    }
    else {
      uVar2 = (undefined1)(param_1 >> 8);
      if ('+' < cVar1) {
        switch(CONCAT11(uVar2,cVar1 + -0x2c)) {
        case 0:
          goto switchD_1040_11dc_caseD_1;
        case 1:
          goto switchD_1040_11dc_caseD_2;
        case 2:
          goto switchD_1040_11dc_caseD_3;
        case 3:
          goto switchD_1040_11dc_caseD_4;
        case 4:
          goto switchD_1040_11dc_caseD_5;
        case 5:
          goto switchD_1040_11dc_caseD_6;
        default:
          goto switchD_1040_11dc_default;
        }
      }
      switch(CONCAT11(uVar2,cVar1 + -1)) {
      case 0:
        goto switchD_1040_11dc_caseD_0;
      case 1:
switchD_1040_11dc_caseD_1:
        param_3 = param_3 + -1;
        break;
      case 2:
switchD_1040_11dc_caseD_2:
        break;
      case 3:
switchD_1040_11dc_caseD_3:
        param_3 = param_3 + 1;
        break;
      case 4:
switchD_1040_11dc_caseD_4:
        param_3 = param_3 + 1;
        goto LAB_1040_1234;
      case 5:
switchD_1040_11dc_caseD_5:
        param_3 = param_3 + 1;
        goto LAB_1040_124e;
      case 6:
switchD_1040_11dc_caseD_6:
        goto LAB_1040_124e;
      case 7:
        goto switchD_1040_11dc_caseD_7;
      default:
        goto switchD_1040_11dc_default;
      }
      *param_5 = param_3;
      param_2 = param_2 + 1;
    }
  }
  *param_4 = param_2;
switchD_1040_11dc_default:
  return;
}


