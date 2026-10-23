// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 10d0:049e; signature and types are provisional.
// Calls: [USER::CHANGEMENU, FUN_1048_0000, USER::GETMENU, USER::GETSUBMENU, FUN_1048_4fd4, USER::CREATEMENU, FUN_1060_0808, USER::DESTROYMENU, USER::DRAWMENUBAR]
// Callers: [FUN_1078_5262, FUN_10c8_0ed2, FUN_1040_1afe, FUN_1050_1538, FUN_1090_1308, FUN_1008_337a, FUN_1020_0e2e, FUN_1098_0ba6, FUN_1040_1bac, FUN_1020_0af6, FUN_1028_127e]

void __cdecl16far FUN_10d0_049e(void)

{
  undefined2 uVar1;
  undefined2 uVar2;
  char *pcVar3;
  int unaff_BP;
  uint uVar4;
  int *piVar5;
  undefined2 uVar6;
  undefined2 unaff_SS;
  int iVar7;
  undefined1 local_114 [128];
  undefined1 local_94 [128];
  undefined2 local_14;
  int local_12;
  uint local_10;
  int local_e;
  char *local_c;
  int local_a;
  int *local_8;
  char *local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  uVar4 = 0;
  uVar2 = DAT_10d8_4dc6;
  uVar1 = GETMENU();
  uVar6 = uVar1;
  local_12 = GETSUBMENU(0x32f0,5);
  local_e = CREATEMENU(0x32f0,uVar6,uVar2);
  if (local_e == 0) {
    return;
  }
  if (DAT_10d8_4ef0 != (int *)0x0) {
    local_10 = 0;
    local_a = 0;
    iVar7 = *DAT_10d8_4ef0;
    local_c = (char *)(iVar7 + 0x73);
    pcVar3 = (char *)(iVar7 + 0x28);
    piVar5 = (int *)*(undefined2 *)(iVar7 + 0x3f);
    local_14 = uVar1;
    local_8 = piVar5;
    local_6 = pcVar3;
    while( true ) {
      for (; pcVar3 < local_c; pcVar3 = pcVar3 + 5) {
        if ((*(int *)(pcVar3 + 3) != 0) &&
           (((*(byte *)(**(int **)(pcVar3 + 3) + 8) & 4) != 0 ||
            ((*(byte *)(**(int **)(pcVar3 + 3) + 9) & 1) == 0)))) {
          *(int *)(local_10 * 2 + 0x425e) = local_a;
          FUN_1060_0808(0,0,local_94,*(undefined2 *)(pcVar3 + 3));
          FUN_1048_4fd4(0,0,0,local_94,(local_10 & 0xff) + 0x41,0x21,local_114);
          CHANGEMENU(0x1048,0x100,local_10 + 0x77,local_114,unaff_SS,0);
          local_10 = local_10 + 1;
        }
        local_a = local_a + 1;
      }
      uVar4 = local_10;
      if ((piVar5 == (int *)0x0) || (pcVar3 = (char *)*piVar5, *pcVar3 != '\x0f')) break;
      local_c = pcVar3 + *(int *)(pcVar3 + 0x24) * 5 + 0x28;
      pcVar3 = (char *)(*piVar5 + 0x28);
      piVar5 = (int *)0x0;
    }
  }
  uVar6 = 0x1048;
  FUN_1048_0000(local_114,0x203);
  if (local_12 == 0) {
    if (uVar4 == 0) goto LAB_10d0_064c;
    CHANGEMENU(0x1048,0x10,local_e,local_114,unaff_SS,0x76);
    uVar1 = 0x76;
    uVar2 = 0x200;
  }
  else {
    if (uVar4 == 0) {
      iVar7 = 0x76;
      uVar6 = 0x401;
    }
    else {
      uVar6 = 0x410;
      iVar7 = local_e;
    }
    CHANGEMENU(0x1048,uVar6,iVar7,local_114,unaff_SS,6);
    uVar1 = 5;
    uVar2 = 0x610;
  }
  uVar6 = 0x32f0;
  CHANGEMENU(0x32f0,uVar2,0,0,0,uVar1);
LAB_10d0_064c:
  uVar2 = uVar6;
  if (uVar4 == 0) {
    uVar2 = 0x32f0;
    DESTROYMENU(uVar6,local_e);
  }
  DRAWMENUBAR(uVar2,DAT_10d8_4dc6);
  return;
}


