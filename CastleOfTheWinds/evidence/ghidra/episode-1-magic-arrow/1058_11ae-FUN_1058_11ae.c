// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1058:11ae; signature and types are provisional.
// Calls: []
// Callers: [FUN_1040_0000, FUN_1058_0874, FUN_1090_14b2, FUN_10a8_368c, FUN_1050_1546, FUN_10a8_0808, FUN_1058_062a, FUN_1058_1dba]

void __stdcall16far FUN_1058_11ae(uint param_1,int param_2,int param_3,int *param_4,int *param_5)

{
  char cVar1;
  undefined1 uVar2;
  
  if (param_1 == 0x32) {
switchD_1058_11de_caseD_7:
    param_3 = param_3 + -1;
LAB_1058_1250:
    *param_5 = param_3;
    param_2 = param_2 + -1;
  }
  else {
    if (0x32 < param_1) {
      return;
    }
    cVar1 = (char)param_1;
    if (cVar1 == '+') {
switchD_1058_11de_caseD_0:
      param_3 = param_3 + -1;
LAB_1058_1236:
      *param_5 = param_3;
    }
    else {
      uVar2 = (undefined1)(param_1 >> 8);
      if ('+' < cVar1) {
        switch(CONCAT11(uVar2,cVar1 + -0x2c)) {
        case 0:
          goto switchD_1058_11de_caseD_1;
        case 1:
          goto switchD_1058_11de_caseD_2;
        case 2:
          goto switchD_1058_11de_caseD_3;
        case 3:
          goto switchD_1058_11de_caseD_4;
        case 4:
          goto switchD_1058_11de_caseD_5;
        case 5:
          goto switchD_1058_11de_caseD_6;
        default:
          goto switchD_1058_11de_default;
        }
      }
      switch(CONCAT11(uVar2,cVar1 + -1)) {
      case 0:
        goto switchD_1058_11de_caseD_0;
      case 1:
switchD_1058_11de_caseD_1:
        param_3 = param_3 + -1;
        break;
      case 2:
switchD_1058_11de_caseD_2:
        break;
      case 3:
switchD_1058_11de_caseD_3:
        param_3 = param_3 + 1;
        break;
      case 4:
switchD_1058_11de_caseD_4:
        param_3 = param_3 + 1;
        goto LAB_1058_1236;
      case 5:
switchD_1058_11de_caseD_5:
        param_3 = param_3 + 1;
        goto LAB_1058_1250;
      case 6:
switchD_1058_11de_caseD_6:
        goto LAB_1058_1250;
      case 7:
        goto switchD_1058_11de_caseD_7;
      default:
        goto switchD_1058_11de_default;
      }
      *param_5 = param_3;
      param_2 = param_2 + 1;
    }
  }
  *param_4 = param_2;
switchD_1058_11de_default:
  return;
}


