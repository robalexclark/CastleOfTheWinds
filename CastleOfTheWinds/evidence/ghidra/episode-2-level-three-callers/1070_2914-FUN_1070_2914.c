// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1070:2914; signature and types are provisional.
// Calls: [FUN_1040_1d70, FUN_1028_1162, FUN_1070_1bbe, FUN_1050_0ab2]
// Callers: [FUN_1070_0c64]

void __cdecl16far FUN_1070_2914(void)

{
  undefined2 uVar1;
  int *piVar2;
  bool bVar3;
  undefined2 uVar4;
  undefined2 uVar5;
  
  if ((DAT_10d8_4e4c == '\0') || (DAT_10d8_4e4d != '\0')) {
    if ((DAT_10d8_4e43 == '\0') ||
       ((((DAT_10d8_4e45 == '\0' || (DAT_10d8_4e47 == '\0')) || (DAT_10d8_4e49 == '\0')) ||
        (DAT_10d8_4e4a != '\0')))) {
      if (((DAT_10d8_4000 == 0) && (DAT_10d8_4002 == 0)) || (DAT_10d8_4e41 != '\0')) {
        if (((DAT_10d8_3f28 == 0) && (DAT_10d8_3f2a == 0)) || (DAT_10d8_4e3e != '\0')) {
          if ((DAT_10d8_4e3a != '\0') && (DAT_10d8_4e3b == '\0')) {
            FUN_1070_1bbe(1,7,DAT_10d8_4fc6);
            bVar3 = 0xd8ef < DAT_10d8_4d68;
            DAT_10d8_4d68 = DAT_10d8_4d68 + 10000;
            DAT_10d8_4d6a = DAT_10d8_4d6a + (uint)bVar3;
            goto LAB_1070_2a48;
          }
          if ((DAT_10d8_4e36 != '\0') || (DAT_10d8_4e3a != '\0')) {
            FUN_1040_1d70(0,0x157,0x3f7,DAT_10d8_4fc6);
            goto LAB_1070_2a48;
          }
          uVar1 = 2;
          goto LAB_1070_2936;
        }
        FUN_1070_1bbe(1,10,DAT_10d8_4fc6);
        uVar5 = 0xc;
        uVar4 = 0xb;
        uVar1 = 5;
      }
      else {
        FUN_1070_1bbe(1,0xd,DAT_10d8_4fc6);
        uVar5 = 0x10;
        uVar4 = 9;
        uVar1 = 4;
      }
      piVar2 = (int *)FUN_1050_0ab2(DAT_10d8_4e25,DAT_10d8_4e24,6,uVar1,uVar4,uVar5);
      *(byte *)(*piVar2 + 9) = *(byte *)(*piVar2 + 9) | 1;
      goto LAB_1070_2a48;
    }
    uVar1 = 0x16;
  }
  else {
    uVar1 = 0x19;
  }
LAB_1070_2936:
  FUN_1070_1bbe(1,uVar1,DAT_10d8_4fc6);
LAB_1070_2a48:
  DAT_10d8_023a = FUN_1028_1162(DAT_10d8_4e25,DAT_10d8_4e24);
  return;
}


