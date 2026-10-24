// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1010:0724; signature and types are provisional.
// Calls: [FUN_1010_151c, FUN_1010_1368, FUN_1010_25f8]
// Callers: [FUN_1098_0ba6, FUN_1098_01fe]

undefined2 __cdecl16far FUN_1010_0724(int *param_1,int param_2,uint param_3,uint param_4)

{
  int *piVar1;
  undefined2 local_6;
  
  local_6 = 0;
  if ((param_3 == 4) ||
     (((param_4 != 0 && (param_4 < 0x8000)) && ((param_3 == 0 || (param_3 == 0x40)))))) {
    piVar1 = param_1 + 0x50;
    FUN_1010_151c(param_1);
    FUN_1010_1368(param_1);
    if ((param_3 & 4) == 0) {
      if (param_2 == 0) {
        param_2 = FUN_1010_25f8(param_4);
        if (param_2 == 0) {
          return 0xffff;
        }
        *(byte *)(param_1 + 3) = *(byte *)(param_1 + 3) & 0xfb;
        *(byte *)(param_1 + 3) = *(byte *)(param_1 + 3) | 8;
        *(undefined1 *)piVar1 = 0;
      }
      else {
        DAT_10d8_090a = DAT_10d8_090a + 1;
        *(byte *)(param_1 + 3) = *(byte *)(param_1 + 3) & 0xf3;
        *(undefined1 *)piVar1 = 1;
      }
    }
    else {
      *(byte *)(param_1 + 3) = *(byte *)(param_1 + 3) | 4;
      *(undefined1 *)piVar1 = 0;
      param_2 = (int)param_1 + 0xa1;
      param_4 = 1;
    }
    param_1[0x51] = param_4;
    param_1[2] = param_2;
    *param_1 = param_2;
    param_1[1] = 0;
  }
  else {
    local_6 = 0xffff;
  }
  return local_6;
}


