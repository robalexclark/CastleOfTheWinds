// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1060:4db6; signature and types are provisional.
// Calls: [FUN_1060_517e, FUN_1010_0424, FUN_1010_03fe, FUN_1010_041a, FUN_1060_5150, FUN_1060_0000]
// Callers: [FUN_1020_1acc, FUN_1020_1b86, FUN_1060_4d72]

/* WARNING: Control flow encountered bad instruction data */

char * __stdcall16far
FUN_1060_4db6(undefined2 param_1,undefined2 param_2,undefined2 param_3,undefined2 param_4,
             uint param_5,byte *param_6,char *param_7)

{
  uint *puVar1;
  char *pcVar2;
  char *pcVar3;
  byte bVar4;
  int iVar5;
  uint uVar6;
  uint uVar7;
  byte *pbVar8;
  int unaff_BP;
  char *pcVar9;
  char *pcVar10;
  undefined2 unaff_CS;
  undefined2 unaff_SS;
  char local_6c [80];
  uint local_1c [4];
  undefined2 local_14;
  int local_12;
  uint local_10;
  uint local_e;
  uint local_c;
  char *local_a;
  uint local_8;
  undefined2 local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  local_a = param_7;
  local_12 = 0;
  local_c = 0;
  local_e = 0;
  local_10 = 0;
  local_1c[0] = param_5;
  local_1c[1] = param_4;
  local_1c[2] = param_3;
  local_1c[3] = param_2;
  local_14 = param_1;
LAB_1060_4df7:
  pcVar10 = local_a;
  uVar6 = local_c;
  pbVar8 = param_6 + 1;
  bVar4 = *param_6;
  local_6 = CONCAT11(bVar4,(undefined1)local_6);
  if (bVar4 == 0) {
    *local_a = '\0';
    return param_7;
  }
  if ((bVar4 == 0x25) && ((int)local_c < 5)) goto LAB_1060_4e1c;
  if (bVar4 == 0x5c) {
    param_6 = param_6 + 2;
    bVar4 = *pbVar8;
    local_6 = CONCAT11(bVar4,(undefined1)local_6);
    if (bVar4 == 0x74) {
      pcVar10 = local_a + 1;
      *local_a = '\t';
    }
    else {
      pbVar8 = param_6;
      if (0x74 < bVar4) goto LAB_1060_5109;
      if (bVar4 == 0x6e) {
        pcVar10 = local_a + 1;
        *local_a = '\n';
      }
      else {
        if (bVar4 != 0x72) goto LAB_1060_5109;
        pcVar10 = local_a + 1;
        *local_a = '\r';
      }
    }
  }
  else {
LAB_1060_5109:
    param_6 = pbVar8;
    pcVar10 = local_a + 1;
    *local_a = local_6._1_1_;
  }
  goto LAB_1060_4f08;
LAB_1060_4e1c:
  param_6 = pbVar8;
  pbVar8 = param_6 + 1;
  bVar4 = *param_6;
  local_6 = CONCAT11(bVar4,(undefined1)local_6);
  param_6 = pbVar8;
  if (bVar4 != 0x7a) {
    if (0x7a < bVar4) goto LAB_1060_4df7;
    if (bVar4 == 0x69) {
      local_6 = local_c;
      local_c = local_c + 1;
      uVar6 = local_1c[uVar6];
LAB_1060_4f37:
      iVar5 = FUN_1060_0000(pcVar10,uVar6);
      pcVar10 = pcVar10 + iVar5 + -1;
      goto LAB_1060_4f08;
    }
    if ('i' < (char)bVar4) {
      if (bVar4 == 0x6c) goto LAB_1060_4e7e;
      if (bVar4 == 0x73) {
        pcVar10 = (char *)local_1c[local_c];
        uVar6 = 0xffff;
        goto code_r0x10604f55;
      }
      if (bVar4 == 0x74) {
        iVar5 = FUN_1060_5150(local_1c[local_c]);
        if (iVar5 == 0) {
          if (param_7 == pcVar10) {
            uVar6 = 0x376;
          }
          else {
            uVar6 = 0x377;
          }
          goto LAB_1060_4f37;
        }
        goto LAB_1060_4df7;
      }
      if (bVar4 != 0x75) {
        if (bVar4 == 0x79) {
          puVar1 = local_1c + local_c;
          iVar5 = FUN_1060_5150(*puVar1);
          if ((iVar5 == 0) && (iVar5 = FUN_1060_517e(*puVar1), iVar5 == 0)) goto LAB_1060_5036;
        }
        goto LAB_1060_4df7;
      }
      if (local_12 == 0) {
        local_8 = local_1c[local_c];
        local_6 = 0;
        local_c = local_c + 1;
      }
      else {
        local_8 = local_1c[local_c];
        local_6 = local_1c[local_c + 1];
        local_c = local_c + 2;
        local_12 = 0;
      }
      local_10 = local_8;
      local_e = local_6;
      FUN_1010_0424(unaff_CS,local_8,local_6,local_a,10);
      uVar6 = 0xffff;
      pcVar10 = local_a;
      goto code_r0x10605000;
    }
    if (bVar4 == 0x25) goto LAB_1060_5109;
    if (bVar4 != 0x44) {
      if (bVar4 == 0x61) {
LAB_1060_5036:
        bVar4 = *pbVar8;
        while (bVar4 != 0x25) {
          pbVar8 = pbVar8 + 1;
          bVar4 = *pbVar8;
        }
        if (pbVar8[1] == 0x69) {
          FUN_1060_0000(local_6c,local_1c[local_c]);
        }
        else if (pbVar8[1] == 0x73) {
          local_6c[0] = *(char *)local_1c[local_c];
        }
        if (param_7 == local_a) {
          *local_a = 'A';
        }
        else {
          *local_a = 'a';
        }
        pcVar9 = local_a + 1;
        iVar5 = (int)local_6c[0];
        if ((iVar5 == 0x4f) || (iVar5 == 0x6f)) {
switchD_1060_50b9_caseD_0:
          pcVar9 = local_a + 2;
          local_a[1] = 'n';
        }
        else if ((iVar5 - 0x41U & 3) == 0) {
          unaff_CS = 0x1060;
          switch(iVar5 - 0x41U >> 1) {
          case 0:
          case 2:
          case 4:
          case 10:
          case 0x10:
          case 0x12:
          case 0x14:
          case 0x1a:
            goto switchD_1060_50b9_caseD_0;
          case 1:
          case 3:
          case 9:
          case 0xf:
          case 0x11:
          case 0x13:
          case 0x19:
                    /* WARNING: Bad instruction - Truncating control flow here */
            halt_baddata();
          case 5:
          case 7:
          case 0xb:
          case 0xd:
          case 0x15:
          case 0x17:
                    /* WARNING: Bad instruction - Truncating control flow here */
            halt_baddata();
          }
        }
        pcVar10 = pcVar9 + 1;
        *pcVar9 = ' ';
        goto LAB_1060_4f08;
      }
      if (bVar4 == 99) {
        *local_a = (char)local_1c[local_c];
        local_c = local_c + 1;
        local_a = local_a + 1;
        goto LAB_1060_4f1e;
      }
      if (bVar4 == 100) goto LAB_1060_4e86;
      goto LAB_1060_4df7;
    }
LAB_1060_4e86:
    if (local_12 == 0) {
      local_10 = local_1c[local_c];
      local_e = (int)local_10 >> 0xf;
      local_c = local_c + 1;
      if (((bVar4 == 0x44) && (-1 < (int)local_10 || (int)local_e < 0)) &&
         (((int)local_e < 0 || (local_10 < 10)))) {
        pcVar10 = local_a + 1;
        *local_a = '0';
      }
      FUN_1010_03fe(local_10,pcVar10,10);
    }
    else {
      local_10 = local_1c[local_c];
      local_e = local_1c[local_c + 1];
      local_c = local_c + 2;
      local_8 = local_10;
      local_6 = local_e;
      FUN_1010_041a(unaff_CS,local_10,local_e,local_a,10);
      local_12 = 0;
    }
    unaff_CS = 0x1010;
    uVar6 = 0xffff;
    pcVar9 = pcVar10;
    goto code_r0x10604f01;
  }
  if ((local_10 != 1) || (local_e != 0)) {
    local_a = local_a + 1;
    *pcVar10 = 's';
  }
  goto LAB_1060_4df7;
LAB_1060_4e7e:
  local_12 = 1;
  goto LAB_1060_4e1c;
  while( true ) {
    uVar6 = uVar6 - 1;
    pcVar2 = pcVar10;
    pcVar10 = pcVar10 + 1;
    if (*pcVar2 == '\0') break;
code_r0x10604f55:
    if (uVar6 == 0) break;
  }
  uVar6 = ~uVar6;
  pcVar10 = pcVar10 + -uVar6;
  pcVar9 = local_a;
  for (uVar7 = uVar6 >> 1; uVar7 != 0; uVar7 = uVar7 - 1) {
    pcVar3 = pcVar9;
    pcVar9 = pcVar9 + 2;
    pcVar2 = pcVar10;
    pcVar10 = pcVar10 + 2;
    *(undefined2 *)pcVar3 = *(undefined2 *)pcVar2;
  }
  for (uVar6 = (uint)((uVar6 & 1) != 0); uVar6 != 0; uVar6 = uVar6 - 1) {
    pcVar3 = pcVar9;
    pcVar9 = pcVar9 + 1;
    pcVar2 = pcVar10;
    pcVar10 = pcVar10 + 1;
    *pcVar3 = *pcVar2;
  }
  local_c = local_c + 1;
  uVar6 = 0xffff;
  pcVar10 = local_a;
  do {
    if (uVar6 == 0) break;
    uVar6 = uVar6 - 1;
    pcVar2 = pcVar10;
    pcVar10 = pcVar10 + 1;
  } while (*pcVar2 != '\0');
  local_a = local_a + (~uVar6 - 1);
LAB_1060_4f1e:
  goto LAB_1060_4df7;
  while( true ) {
    uVar6 = uVar6 - 1;
    pcVar2 = pcVar10;
    pcVar10 = pcVar10 + 1;
    if (*pcVar2 == '\0') break;
code_r0x10605000:
    if (uVar6 == 0) break;
  }
  local_a = local_a + (~uVar6 - 1);
  unaff_CS = 0x1010;
  goto LAB_1060_4df7;
  while( true ) {
    uVar6 = uVar6 - 1;
    pcVar2 = pcVar9;
    pcVar9 = pcVar9 + 1;
    if (*pcVar2 == '\0') break;
code_r0x10604f01:
    if (uVar6 == 0) break;
  }
  pcVar10 = pcVar10 + (~uVar6 - 1);
LAB_1060_4f08:
  local_a = pcVar10;
  goto LAB_1060_4df7;
}


