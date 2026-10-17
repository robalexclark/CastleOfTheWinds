// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10a8:1e5c; signature and types are provisional.
// Calls: [USER::GETSUBMENU, FUN_1060_4d72, USER::DELETEMENU, USER::GETDLGITEM, USER::INVALIDATERECT, USER::MODIFYMENU, USER::INSERTMENU]
// Callers: [FUN_10a8_0000, SPELLMENUDLGPROC, FUN_10b0_0ba6, FUN_1008_336c, FUN_10a8_3914]

void __cdecl16far FUN_10a8_1e5c(void)

{
  int iVar1;
  int iVar2;
  int unaff_BP;
  int *piVar3;
  undefined2 unaff_CS;
  undefined2 unaff_SS;
  undefined2 uVar4;
  undefined2 uVar5;
  undefined1 local_10c [256];
  undefined2 local_c;
  int local_a;
  undefined2 local_8;
  undefined2 local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  local_c = GETSUBMENU(unaff_CS,4);
  local_a = 10;
  local_6 = 9;
  local_8 = 0x82e;
  piVar3 = (int *)&DAT_10f8_082e;
  iVar2 = 9;
  do {
    if (*piVar3 != -1) break;
    local_a = local_a + -1;
    piVar3 = piVar3 + -1;
    iVar2 = iVar2 + -1;
  } while (-1 < iVar2);
  iVar2 = 0;
  if (0 < local_a) {
    piVar3 = (int *)&DAT_10f8_081c;
    do {
      if (*piVar3 == -1) {
        uVar5 = 0x6c;
        uVar4 = 0x372;
        iVar1 = 0;
      }
      else {
        uVar5 = 0x27;
        uVar4 = *(undefined2 *)(*piVar3 * 0xc + 0x63a);
        iVar1 = (int)*(char *)(*piVar3 * 0xc + 0x63e);
      }
      FUN_1060_4d72(0,0,iVar1,uVar4,iVar2,uVar5,local_10c);
      if (iVar2 < DAT_10f8_081a) {
        MODIFYMENU(0x1060,local_10c,unaff_SS,iVar2 + 0x95,0,iVar2 + 0x95);
      }
      else {
        INSERTMENU(0x1060,local_10c,unaff_SS,iVar2 + 0x95,0,0x6a);
      }
      piVar3 = piVar3 + 1;
      iVar2 = iVar2 + 1;
    } while (iVar2 < local_a);
  }
  if (iVar2 < DAT_10f8_081a) {
    do {
      DELETEMENU(0x2cf0,0,iVar2 + 0x95);
      iVar2 = iVar2 + 1;
    } while (iVar2 < DAT_10f8_081a);
  }
  DAT_10f8_081a = local_a;
  iVar2 = 6;
  do {
    iVar1 = GETDLGITEM(0x2cf0,iVar2);
    if (iVar1 != 0) {
      INVALIDATERECT(0x2cf0,0,0,0,iVar1);
    }
    iVar2 = iVar2 + 1;
  } while (iVar2 < 0x10);
  return;
}


