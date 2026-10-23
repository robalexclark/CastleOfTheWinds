// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1090:2e56; signature and types are provisional.
// Calls: [FUN_1048_4fd4, FUN_1090_2f12, FUN_1030_00ca]
// Callers: [FUN_1068_070a]

void __stdcall16far FUN_1090_2e56(int param_1)

{
  uint uVar1;
  int unaff_BP;
  uint uVar2;
  undefined1 local_8c [128];
  uint local_c;
  uint local_a;
  uint local_8;
  uint local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  if (param_1 == 1) {
    if (DAT_10d8_4e22 < (byte)DAT_10d8_0388 >> 1) {
      local_8 = DAT_10d8_0388 >> 1;
      local_c = 0;
    }
    else {
      local_c = DAT_10d8_0388 >> 1;
      local_8 = DAT_10d8_0388;
    }
    uVar2 = local_c;
    if (DAT_10d8_4e23 < (byte)DAT_10d8_038a >> 1) {
      uVar1 = 0;
      local_6 = DAT_10d8_038a >> 1;
      local_a = uVar1;
    }
    else {
      uVar1 = DAT_10d8_038a >> 1;
      local_a = uVar1;
      local_6 = DAT_10d8_038a;
    }
  }
  else {
    uVar1 = 0;
    local_8 = DAT_10d8_0388;
    local_6 = DAT_10d8_038a;
    uVar2 = 0;
  }
  FUN_1090_2f12(7,local_6,local_8,uVar1,uVar2);
  FUN_1048_4fd4(0,0,0,0,0x385,0x69,local_8c);
  FUN_1030_00ca(1,local_8c);
  return;
}


