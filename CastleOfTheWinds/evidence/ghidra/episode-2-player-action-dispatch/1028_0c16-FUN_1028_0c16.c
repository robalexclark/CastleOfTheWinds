// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1028:0c16; signature and types are provisional.
// Calls: [FUN_1040_01c0, FUN_1040_1176, FUN_1040_0066, USER::SETCURSOR, USER::SETCAPTURE, FUN_1040_087a, FUN_1030_0298, USER::SHOWCURSOR]
// Callers: [FUN_1020_04a4]

void __cdecl16far FUN_1028_0c16(void)

{
  char cVar1;
  int iVar2;
  uint uVar3;
  int unaff_BP;
  uint local_8;
  uint local_6 [3];
  
  local_6[2] = unaff_BP + 1;
  local_6[1] = 0x10d8;
  iVar2 = FUN_1040_0066(&local_8,local_6);
  if (((iVar2 == 0) ||
      (uVar3 = FUN_1040_1176(DAT_10d8_4e23,DAT_10d8_4e22,local_8,local_6[0]), 1 < uVar3)) ||
     ((cVar1 = *(char *)((local_6[0] * 0x40 + local_8) * 3 + 0xcf2), cVar1 != '\"' &&
      ((cVar1 != '=' && (cVar1 != -0x5f)))))) {
    iVar2 = FUN_1040_087a(0x22,&local_8,local_6,DAT_10d8_4e23,DAT_10d8_4e22);
    if ((iVar2 == 0) &&
       ((iVar2 = FUN_1040_087a(0x3d,&local_8,local_6,DAT_10d8_4e23,DAT_10d8_4e22), iVar2 == 0 &&
        (iVar2 = FUN_1040_087a(0xa1,&local_8,local_6,DAT_10d8_4e23,DAT_10d8_4e22), iVar2 == 0)))) {
      local_6[0] = (uint)DAT_10d8_4e22;
      local_8 = (uint)DAT_10d8_4e23;
    }
    FUN_1040_01c0(local_8,local_6[0]);
  }
  if (DAT_10d8_423c == 0) {
    SHOWCURSOR(0x1040,1);
  }
  FUN_1030_0298(0,0x27e);
  DAT_10d8_4fc4 = DAT_10d8_3d84;
  SETCURSOR(0x1030,DAT_10d8_3d84);
  DAT_10d8_0238 = 0x35;
  SETCAPTURE(0x32f0,DAT_10d8_4fc6);
  DAT_10d8_0098 = 6;
  return;
}


