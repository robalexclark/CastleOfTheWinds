// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1010:001a; signature and types are provisional.
// Calls: [FUN_1010_0e05, FUN_1010_111b, FUN_1010_0e13, KERNEL::INITTASK, KERNEL::WAITEVENT, FUN_1010_0f04, USER::INITAPP, FUN_1010_0d26, FUN_1010_1086, FUN_1010_0cfa, KERNEL::GETVERSION, KERNEL::DOS3CALL, FUN_1010_21bc]
// Callers: []

void entry(void)

{
  code *pcVar1;
  int iVar2;
  int iVar3;
  uint in_CX;
  undefined2 in_BX;
  undefined2 unaff_SI;
  undefined2 unaff_DI;
  undefined2 unaff_ES;
  undefined2 unaff_CS;
  bool bVar4;
  undefined4 uVar5;
  undefined2 uVar6;
  
  do {
    uVar5 = INITTASK(unaff_CS,0);
    iVar2 = (int)uVar5;
    if (iVar2 != 0) {
      bVar4 = in_CX < 0xff00;
      in_CX = in_CX + 0x100;
      DAT_10f8_089c = unaff_ES;
      if (bVar4) {
        uVar6 = 0x4d;
        DAT_10f8_0862 = in_CX;
        DAT_10f8_0864 = unaff_SI;
        DAT_10f8_0866 = unaff_DI;
        DAT_10f8_0868 = in_BX;
        DAT_10f8_086a = unaff_ES;
        DAT_10f8_086c = (int)((ulong)uVar5 >> 0x10);
        DAT_10f8_089e = GETVERSION(0x2cf0);
        if ((DAT_1010_0010 & 1) == 0) {
          pcVar1 = (code *)swi(0x21);
          DAT_10f8_08a0 = (*pcVar1)();
        }
        else {
          uVar6 = 0x1010;
          DAT_10f8_08a0 = DOS3CALL(0x1010);
        }
        if ((DAT_1010_0010 & 1) == 0) {
          DAT_10f8_08a3 = 0;
        }
        WAITEVENT(0x1010,0,uVar6);
        iVar3 = INITAPP(0x2cf0,DAT_10f8_0866);
        iVar2 = 0;
        if (iVar3 != 0) {
          FUN_1010_0d26();
          FUN_1010_0f04(0x2cf0);
          FUN_1010_1086();
          FUN_1010_21bc();
          uVar6 = FUN_1010_0cfa(DAT_10f8_08d4,DAT_10f8_08d6,DAT_10f8_08d8);
          FUN_1010_0e05(0x2cf0,uVar6);
          FUN_1010_111b();
          return;
        }
      }
    }
    unaff_CS = 0x2cf0;
    FUN_1010_0e13(0x2cf0,CONCAT11((char)((uint)iVar2 >> 8),0xff));
  } while( true );
}


