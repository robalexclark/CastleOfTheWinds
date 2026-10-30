// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1090:1e5c; signature and types are provisional.
// Calls: [FUN_1048_4fd4, USER::MODIFYMENU, USER::GETSUBMENU, USER::GETDLGITEM, USER::INVALIDATERECT, USER::INSERTMENU, USER::DELETEMENU]
// Callers: [FUN_1008_337a, FUN_1090_38c8, SPELLMENUDLGPROC, FUN_1098_0ba6, FUN_1090_0000]

void __cdecl16far FUN_1090_1e5c(void)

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
  uStack_4 = 0x10d8;
  local_c = GETSUBMENU(unaff_CS,4);
  local_a = 10;
  local_6 = 9;
  local_8 = 0x74c;
  piVar3 = (int *)&DAT_10d8_074c;
  iVar2 = 9;
  do {
    if (*piVar3 != -1) break;
    local_a = local_a + -1;
    piVar3 = piVar3 + -1;
    iVar2 = iVar2 + -1;
  } while (-1 < iVar2);
  iVar2 = 0;
  if (0 < local_a) {
    piVar3 = (int *)&DAT_10d8_073a;
    do {
      if (*piVar3 == -1) {
        uVar5 = 0x6c;
        uVar4 = 0x372;
        iVar1 = 0;
      }
      else {
        uVar5 = 0x27;
        uVar4 = *(undefined2 *)(*piVar3 * 0xc + 0x558);
        iVar1 = (int)*(char *)(*piVar3 * 0xc + 0x55c);
      }
      FUN_1048_4fd4(0,0,iVar1,uVar4,iVar2,uVar5,local_10c);
      if (iVar2 < DAT_10d8_0738) {
        MODIFYMENU(0x1048,local_10c,unaff_SS,iVar2 + 0x95,0,iVar2 + 0x95);
      }
      else {
        INSERTMENU(0x1048,local_10c,unaff_SS,iVar2 + 0x95,0,0x6a);
      }
      piVar3 = piVar3 + 1;
      iVar2 = iVar2 + 1;
    } while (iVar2 < local_a);
  }
  if (iVar2 < DAT_10d8_0738) {
    do {
      DELETEMENU(0x32f0,0,iVar2 + 0x95);
      iVar2 = iVar2 + 1;
    } while (iVar2 < DAT_10d8_0738);
  }
  DAT_10d8_0738 = local_a;
  iVar2 = 6;
  do {
    iVar1 = GETDLGITEM(0x32f0,iVar2);
    if (iVar1 != 0) {
      INVALIDATERECT(0x32f0,0,0,0,iVar1);
    }
    iVar2 = iVar2 + 1;
  } while (iVar2 < 0x10);
  return;
}


