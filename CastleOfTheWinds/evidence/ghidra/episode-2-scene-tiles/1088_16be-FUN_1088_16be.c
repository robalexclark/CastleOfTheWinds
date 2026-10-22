// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1088:16be; signature and types are provisional.
// Calls: [GDI::SETROP2, GDI::MOVETO, GDI::LINETO]
// Callers: [FUN_1088_1656]

void __stdcall16far FUN_1088_16be(int param_1)

{
  byte bVar1;
  byte bVar2;
  int iVar3;
  int iVar4;
  uint uVar5;
  int iVar6;
  int iVar7;
  undefined2 unaff_CS;
  
  bVar1 = DAT_10d8_4e22;
  if (param_1 != 0) {
    bVar1 = DAT_10d8_4e24;
  }
  bVar2 = DAT_10d8_4e23;
  if (param_1 != 0) {
    bVar2 = DAT_10d8_4e25;
  }
  iVar3 = (((uint)bVar2 - DAT_10d8_4e26) - DAT_10d8_3d92) * 0x20;
  iVar4 = (((uint)bVar1 - DAT_10d8_4e26) - DAT_10d8_4cee) * 0x20;
  uVar5 = ((uint)bVar2 - DAT_10d8_3d92) + DAT_10d8_4e26 + 1;
  iVar6 = ((uVar5 - DAT_10d8_038a & -(uint)(uVar5 < DAT_10d8_038a)) + DAT_10d8_038a) * 0x20 + -1;
  uVar5 = (DAT_10d8_4e26 - DAT_10d8_4cee) + (uint)bVar1 + 1;
  iVar7 = ((uVar5 - DAT_10d8_0388 & -(uint)(uVar5 < DAT_10d8_0388)) + DAT_10d8_0388) * 0x20 + -1;
  SETROP2(unaff_CS,6);
  MOVETO(0x32f0,iVar4,iVar3);
  LINETO(0x32f0,iVar7,iVar3);
  LINETO(0x32f0,iVar7,iVar6);
  LINETO(0x32f0,iVar4,iVar6);
  LINETO(0x32f0,iVar4,iVar3);
  SETROP2(0x32f0,0xd);
  return;
}


