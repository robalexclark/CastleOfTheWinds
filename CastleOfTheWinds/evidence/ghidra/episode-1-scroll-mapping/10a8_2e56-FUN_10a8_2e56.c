// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10a8:2e56; signature and types are provisional.
// Calls: [FUN_1060_4d72, FUN_10a8_2f12, FUN_1048_00ca]
// Callers: [FUN_1080_070a]

void __stdcall16far FUN_10a8_2e56(int param_1)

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
  uStack_4 = 0x10f8;
  if (param_1 == 1) {
    if (DAT_10f8_4d1c < (byte)DAT_10f8_0480 >> 1) {
      local_8 = DAT_10f8_0480 >> 1;
      local_c = 0;
    }
    else {
      local_c = DAT_10f8_0480 >> 1;
      local_8 = DAT_10f8_0480;
    }
    uVar2 = local_c;
    if (DAT_10f8_4d1d < (byte)DAT_10f8_0482 >> 1) {
      uVar1 = 0;
      local_6 = DAT_10f8_0482 >> 1;
      local_a = uVar1;
    }
    else {
      uVar1 = DAT_10f8_0482 >> 1;
      local_a = uVar1;
      local_6 = DAT_10f8_0482;
    }
  }
  else {
    uVar1 = 0;
    local_8 = DAT_10f8_0480;
    local_6 = DAT_10f8_0482;
    uVar2 = 0;
  }
  FUN_10a8_2f12(7,local_6,local_8,uVar1,uVar2);
  FUN_1060_4d72(0,0,0,0,0x385,0x69,local_8c);
  FUN_1048_00ca(1,local_8c);
  return;
}


