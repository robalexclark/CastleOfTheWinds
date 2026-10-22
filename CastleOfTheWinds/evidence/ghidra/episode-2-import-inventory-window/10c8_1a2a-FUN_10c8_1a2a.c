// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 10c8:1a2a; signature and types are provisional.
// Calls: []
// Callers: [INVENTORYWNDPROC]

void __stdcall16far FUN_10c8_1a2a(int *param_1,uint param_2)

{
  byte bVar1;
  
  if (param_2 == 0x6c) {
    *param_1 = *param_1 + (DAT_10d8_078c >> 1);
  }
  else if (param_2 < 0x6d) {
    bVar1 = (byte)param_2;
    if (bVar1 == 0x68) {
      *param_1 = *param_1 - (DAT_10d8_078c >> 1);
    }
    else if (bVar1 < 0x69) {
      if (bVar1 == 0x48) {
        *param_1 = 0;
      }
      else if (bVar1 == 0x4a) {
        param_1[1] = DAT_10d8_422c;
      }
      else if (bVar1 == 0x4b) {
        param_1[1] = 0;
      }
      else if (bVar1 == 0x4c) {
        *param_1 = DAT_10d8_422a;
      }
    }
    else if (bVar1 == 0x6a) {
      param_1[1] = param_1[1] + (DAT_10d8_078c >> 1);
    }
    else if (bVar1 == 0x6b) {
      param_1[1] = param_1[1] - (DAT_10d8_078c >> 1);
    }
  }
  return;
}


