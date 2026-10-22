// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10b0:24c2; signature and types are provisional.
// Calls: [FUN_1010_00bc, FUN_1010_02ea, KERNEL::GETTEMPFILENAME, KERNEL::OPENFILE, FUN_1010_042e, FUN_1010_09dc, FUN_10b0_1724]
// Callers: [FUN_10b0_01fe, FUN_1050_0494]

undefined2 __cdecl16far FUN_10b0_24c2(void)

{
  int *piVar1;
  int iVar2;
  int iVar3;
  int iVar4;
  char *pcVar5;
  char *pcVar6;
  int unaff_BP;
  undefined2 unaff_CS;
  undefined2 unaff_SS;
  undefined1 local_198 [256];
  undefined1 local_98 [136];
  undefined1 local_10;
  char local_f;
  int local_e;
  int local_c;
  char *local_a;
  undefined2 local_8;
  char *local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  local_6 = (char *)GETTEMPFILENAME(unaff_CS,local_198,unaff_SS,0,0x845,0x10f8);
  iVar2 = OPENFILE(0x2cf0,0x1002,local_98,unaff_SS,local_198);
  if (iVar2 == -1) {
    return 0;
  }
  iVar2 = FUN_1010_042e(iVar2,0x848);
  if (iVar2 == 0) goto LAB_10b0_2750;
  ((undefined2 *)&DAT_10f8_3d8e)[DAT_10f8_0096 * 0x12] = local_6;
  iVar3 = FUN_1010_02ea((undefined2 *)&DAT_10f8_3cfa,4,1,iVar2);
  if (((iVar3 == 1) && (iVar3 = FUN_1010_02ea((undefined2 *)&DAT_10f8_4de0,10,1,iVar2), iVar3 == 1))
     && (iVar3 = FUN_1010_02ea((undefined2 *)&DAT_10f8_4154,2,1,iVar2), iVar3 == 1)) {
    if (DAT_10f8_4154 != (undefined2 *)0x0) {
      iVar3 = 0xe;
      if (1 < *(uint *)*DAT_10f8_4154) {
        iVar3 = *(int *)*DAT_10f8_4154 * 10 + 4;
      }
      iVar4 = FUN_1010_02ea((int *)*DAT_10f8_4154,1,iVar3,iVar2);
      if (iVar4 != iVar3) goto LAB_10b0_2747;
    }
    iVar3 = 0;
    local_c = iVar2;
    do {
      iVar2 = local_c;
      local_8 = (int *)CONCAT11(*(undefined1 *)(iVar3 + 0xce2),(undefined1)local_8);
      pcVar6 = (char *)(iVar3 + 0xce5);
      iVar4 = 1;
      local_a = (char *)CONCAT11((char)((uint)(iVar3 + 0xce2) >> 8) + '0',(char)(iVar3 + 0xce2));
      pcVar5 = pcVar6;
      if (pcVar6 < local_a) {
        do {
          local_6 = pcVar5;
          local_e = iVar3;
          if ((*pcVar6 == local_8._1_1_) && (iVar4 != 0xff)) {
            iVar4 = iVar4 + 1;
          }
          else {
            local_10 = (undefined1)iVar4;
            local_f = local_8._1_1_;
            iVar3 = FUN_1010_02ea(&local_10,1,2,iVar2);
            if (iVar3 != 2) goto LAB_10b0_2747;
            local_8 = (int *)CONCAT11(*pcVar6,(undefined1)local_8);
            iVar4 = 1;
          }
          pcVar6 = pcVar6 + 3;
          iVar3 = local_e;
          pcVar5 = local_6;
        } while (pcVar6 < local_a);
      }
      local_10 = (undefined1)iVar4;
      local_f = local_8._1_1_;
      iVar4 = FUN_1010_02ea(&local_10,1,2,iVar2);
      if (iVar4 != 2) goto LAB_10b0_2747;
      iVar3 = iVar3 + 1;
    } while (iVar3 < 3);
    iVar3 = FUN_1010_02ea((undefined2 *)&DAT_10f8_4960,2,0x100,iVar2);
    if (iVar3 == 0x100) {
      local_8 = (int *)&DAT_10f8_4962;
      do {
        if ((int *)*local_8 != (int *)0x0) {
          piVar1 = (int *)*(int *)*local_8;
          iVar3 = FUN_1010_02ea(piVar1,8,1,local_c);
          iVar2 = local_c;
          if (iVar3 != 1) break;
          if (*piVar1 != 0) {
            iVar3 = *(int *)*piVar1;
            local_6 = (char *)s_XXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXX_10f8_0010 + 0x16;
            if (1 < *(byte *)(*(int *)*piVar1 + 0x12)) {
              local_6 = (char *)((uint)*(byte *)(iVar3 + 0x12) * 4 + 0x22);
            }
            pcVar5 = (char *)FUN_1010_02ea(iVar3,1,local_6,local_c);
            iVar2 = local_c;
            if ((pcVar5 != local_6) ||
               ((*(int *)(iVar3 + 8) != 0 &&
                (iVar3 = FUN_10b0_1724(local_c,*(undefined2 *)(iVar3 + 8)), iVar2 = local_c,
                iVar3 == 0)))) break;
          }
          if ((piVar1[1] != 0) &&
             (iVar3 = FUN_10b0_1724(local_c,piVar1[1]), iVar2 = local_c, iVar3 == 0)) break;
        }
        local_8 = local_8 + 1;
        if ((int *)&DAT_10f8_4b60 <= local_8) {
          FUN_1010_00bc(local_c);
          return 1;
        }
      } while( true );
    }
  }
LAB_10b0_2747:
  FUN_1010_00bc(iVar2);
LAB_10b0_2750:
  FUN_1010_09dc(0x1010,local_198);
  ((undefined2 *)&DAT_10f8_3d8e)[DAT_10f8_0096 * 0x12] = 0;
  return 0;
}


