// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 10c8:1994; signature and types are provisional.
// Calls: []
// Callers: [INVENTORYWNDPROC]

void __stdcall16far FUN_10c8_1994(int *param_1,undefined2 param_2)

{
  switch(param_2) {
  case 0x21:
    param_1[1] = 0;
    break;
  case 0x22:
    param_1[1] = DAT_10d8_422c;
    break;
  case 0x23:
    *param_1 = DAT_10d8_422a;
    break;
  case 0x24:
    *param_1 = 0;
    break;
  case 0x25:
    *param_1 = *param_1 - (DAT_10d8_078c >> 1);
    break;
  case 0x26:
    param_1[1] = param_1[1] - (DAT_10d8_078c >> 1);
    break;
  case 0x27:
    *param_1 = *param_1 + (DAT_10d8_078c >> 1);
    break;
  case 0x28:
    param_1[1] = param_1[1] + (DAT_10d8_078c >> 1);
  }
  return;
}


