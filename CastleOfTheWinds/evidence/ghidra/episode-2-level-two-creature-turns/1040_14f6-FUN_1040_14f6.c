// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1040:14f6; signature and types are provisional.
// Calls: [FUN_1000_1e7a, FUN_1040_12e0, FUN_1040_155a]
// Callers: [FUN_1068_070a, FUN_1078_440c]

void __stdcall16far FUN_1040_14f6(uint param_1,int param_2)

{
  uint uVar1;
  bool bVar2;
  
  bVar2 = DAT_10d8_4e0c < param_1;
  DAT_10d8_4e0c = DAT_10d8_4e0c - param_1;
  DAT_10d8_4e0e = (DAT_10d8_4e0e - param_2) - (uint)bVar2;
  if ((DAT_10d8_4e0e < 1) && ((DAT_10d8_4e0e < 0 || (DAT_10d8_4e0c == 0)))) {
    FUN_1000_1e7a(4);
  }
  else {
    while ((1 < DAT_10d8_4e0a &&
           ((uVar1 = FUN_1040_12e0(), DAT_10d8_4e0e <= param_2 &&
            ((DAT_10d8_4e0e < param_2 || (DAT_10d8_4e0c < uVar1))))))) {
      FUN_1040_155a();
    }
  }
  return;
}


