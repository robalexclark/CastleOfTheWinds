// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1040:131e; signature and types are provisional.
// Calls: [FUN_1040_1396, FUN_1040_12a2]
// Callers: [FUN_1068_070a, FUN_1028_0d36, FUN_1028_14c2, FUN_1008_3168]

void __stdcall16far FUN_1040_131e(uint param_1,int param_2)

{
  uint uVar1;
  bool bVar2;
  
  bVar2 = CARRY2(DAT_10d8_4e0c,param_1);
  DAT_10d8_4e0c = DAT_10d8_4e0c + param_1;
  DAT_10d8_4e0e = DAT_10d8_4e0e + param_2 + (uint)bVar2;
  if (DAT_10d8_4e0a < 0x1d) {
    uVar1 = FUN_1040_12a2();
    if ((param_2 <= DAT_10d8_4e0e) && ((param_2 < DAT_10d8_4e0e || (uVar1 <= DAT_10d8_4e0c)))) {
      do {
        do {
          FUN_1040_1396();
          uVar1 = FUN_1040_12a2();
        } while (param_2 < DAT_10d8_4e0e);
      } while ((param_2 <= DAT_10d8_4e0e) && (uVar1 <= DAT_10d8_4e0c));
    }
  }
  if ((DAT_10d8_4e12 <= DAT_10d8_4e0e) &&
     ((DAT_10d8_4e12 < DAT_10d8_4e0e || (DAT_10d8_4e10 < DAT_10d8_4e0c)))) {
    DAT_10d8_4e10 = DAT_10d8_4e0c;
    DAT_10d8_4e12 = DAT_10d8_4e0e;
  }
  return;
}


