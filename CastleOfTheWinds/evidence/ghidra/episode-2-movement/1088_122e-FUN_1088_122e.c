// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1088:122e; signature and types are provisional.
// Calls: [USER::SETRECT, USER::INVALIDATERECT]
// Callers: [FUN_1028_0000]

void __stdcall16far FUN_1088_122e(void)

{
  uint uVar1;
  uint uVar2;
  int unaff_BP;
  undefined2 unaff_CS;
  undefined2 unaff_SS;
  undefined1 local_c [8];
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  uVar1 = DAT_10d8_4e26 + (uint)DAT_10d8_4e23;
  uVar2 = (uint)DAT_10d8_4e22 + DAT_10d8_4e26;
  SETRECT(unaff_CS,((((uVar2 - DAT_10d8_0388 & -(uint)(uVar2 < DAT_10d8_0388)) + DAT_10d8_0388) -
                    DAT_10d8_4cee) + 1) * 0x20,
          ((((uVar1 - DAT_10d8_038a & -(uint)(uVar1 < DAT_10d8_038a)) + DAT_10d8_038a) -
           DAT_10d8_3d92) + 1) * 0x20,(((uint)DAT_10d8_4e22 - DAT_10d8_4cee) - DAT_10d8_4e26) * 0x20
          ,(((uint)DAT_10d8_4e23 - DAT_10d8_4e26) - DAT_10d8_3d92) * 0x20,local_c);
  INVALIDATERECT(0x32f0,0,local_c,unaff_SS,DAT_10d8_4fc6);
  return;
}


