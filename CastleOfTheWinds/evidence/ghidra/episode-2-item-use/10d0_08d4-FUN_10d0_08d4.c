// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 10d0:08d4; signature and types are provisional.
// Calls: [USER::INVALIDATERECT, USER::SETRECT]
// Callers: [FUN_1090_1308, FUN_1040_1bac, FUN_1040_1afe, FUN_10c8_0ed2, FUN_1050_1538]

void __cdecl16far FUN_10d0_08d4(void)

{
  int unaff_BP;
  undefined2 *puVar1;
  int iVar2;
  undefined2 unaff_CS;
  undefined2 unaff_SS;
  undefined1 local_c [8];
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  SETRECT(unaff_CS,DAT_10d8_078c,DAT_10d8_078a * 5,0,0,local_c);
  INVALIDATERECT(0x32f0,1,local_c,unaff_SS,DAT_10d8_4e8e);
  SETRECT(0x32f0,DAT_10d8_078c * 6,DAT_10d8_078a,DAT_10d8_078c,0,local_c);
  INVALIDATERECT(0x32f0,1,local_c,unaff_SS,DAT_10d8_4e8e);
  SETRECT(0x32f0,DAT_10d8_078c * 6,DAT_10d8_078a * 5,DAT_10d8_078c,DAT_10d8_078a << 2,local_c);
  INVALIDATERECT(0x32f0,1,local_c,unaff_SS,DAT_10d8_4e8e);
  iVar2 = 0;
  if (0 < DAT_10d8_4dc2) {
    puVar1 = (undefined2 *)&DAT_10d8_4c66;
    do {
      INVALIDATERECT(0x32f0,1,0,0,*puVar1);
      puVar1 = (undefined2 *)((int)puVar1 + 0x11);
      iVar2 = iVar2 + 1;
    } while (iVar2 < DAT_10d8_4dc2);
  }
  return;
}


