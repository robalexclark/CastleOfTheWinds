// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1010:0d26; signature and types are provisional.
// Calls: [FUN_1010_0ecc, FUN_1010_21c8, KERNEL::DOS3CALL]
// Callers: [entry]

void __cdecl16far FUN_1010_0d26(void)

{
  byte *pbVar1;
  byte *pbVar2;
  byte *pbVar3;
  int iVar4;
  code *pcVar5;
  int iVar6;
  undefined2 in_BX;
  int unaff_BP;
  byte *pbVar7;
  byte *pbVar8;
  undefined2 unaff_ES;
  undefined2 uVar9;
  undefined2 uVar10;
  undefined2 unaff_SS;
  bool bVar11;
  
  uVar9 = 0x1010;
  if ((DAT_1010_0010 & 1) == 0) {
    pcVar5 = (code *)swi(0x21);
    (*pcVar5)(unaff_BP + 1);
  }
  else {
    uVar9 = 0x2cf0;
    DOS3CALL(0x1010,0x10f8);
  }
  uVar10 = 0x1010;
  DAT_10f8_0888._0_2_ = in_BX;
  DAT_10f8_0888._2_2_ = unaff_ES;
  if ((DAT_1010_0010 & 1) == 0) {
    pcVar5 = (code *)swi(0x21);
    (*pcVar5)();
  }
  else {
    uVar9 = 0x1010;
    uVar10 = 0x2cf0;
    DOS3CALL(0x1010);
  }
  if (*(int *)&DAT_10f8_0a22 != 0) {
    bVar11 = false;
    (*(code *)*(undefined2 *)&DAT_10f8_0a20)(uVar10,uVar9);
    if (bVar11) {
      FUN_1010_21c8();
      return;
    }
    (*(code *)*(undefined2 *)&DAT_10f8_0a20)(uVar10);
  }
  iVar4 = *(int *)((char *)s_XXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXX_10f8_0010 + 0x1c);
  if (iVar4 != 0) {
    pbVar8 = (byte *)0x0;
    do {
      if (*pbVar8 == 0) break;
      iVar6 = 0xd;
      pbVar7 = (byte *)s__C_FILE_INFO__10f8_087a;
      bVar11 = false;
      do {
        if (iVar6 == 0) break;
        iVar6 = iVar6 + -1;
        pbVar3 = pbVar8;
        pbVar8 = pbVar8 + 1;
        pbVar1 = pbVar7;
        pbVar7 = pbVar7 + 1;
        bVar11 = *pbVar1 == *pbVar3;
      } while (bVar11);
      if (bVar11) {
        pbVar7 = (byte *)0x8ac;
        goto LAB_1010_0dcd;
      }
      iVar6 = 0x7fff;
      bVar11 = true;
      do {
        if (iVar6 == 0) break;
        iVar6 = iVar6 + -1;
        pbVar1 = pbVar8;
        pbVar8 = pbVar8 + 1;
        bVar11 = *pbVar1 == 0;
      } while (!bVar11);
    } while (bVar11);
  }
LAB_1010_0de1:
  FUN_1010_0ecc();
  FUN_1010_0ecc();
  FUN_1010_0ecc();
  return;
LAB_1010_0dcd:
  pbVar1 = pbVar8;
  pbVar2 = pbVar8 + 1;
  if (*pbVar1 < 0x41) goto LAB_1010_0de1;
  pbVar8 = pbVar8 + 2;
  if (*pbVar2 < 0x41) goto LAB_1010_0de1;
  pbVar3 = pbVar7;
  pbVar7 = pbVar7 + 1;
  *pbVar3 = *pbVar2 + 0xbf | (*pbVar1 + 0xbf) * '\x10';
  goto LAB_1010_0dcd;
}


